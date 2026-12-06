# Architecture brief: story\-6395\-s13a\-forecast\-of\-an\-item

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
Paradigm object_oriented. ItemForecast is the aggregate root keyed by item id, owned by Forecasting; it holds the item's completion rows (WhenForecast), start rows (StartForecast) and their IndividualSimulationResult histogram rows, and the rules over them: Completion (built with AggregatedWhenForecast), WhenWorkBegins, StartForecastFor, CompletionForecastFor, HasForecastRowFor, LikelihoodFor, Replace, LeafUnitsWithoutForecast(work). ItemForecast.None(itemId) answers exactly what empty lists answer today. CanBeForecast stays on Feature. Location: Models/Forecast, in namespace Lighthouse.Backend.Models.Forecast beside the row types it holds and the AggregatedWhenForecast it composes, as an owned row of the kernel catalogue claiming Forecasting. It cannot sit in Modules/Forecasting/Domain: the published reader port returns it and Contracts may not reach a Domain type, and the Models (Feature, Delivery, DeliveryCompletionForecast) that take it as an argument may not reach a module. It moves to Modules/Forecasting/Domain together with the row types in the later pure move of the row entity files, behaviour unchanged.
```

#### D2

```text
Read port IItemForecastReader (Modules/Forecasting/Contracts): ForecastsOf(IReadOnlyCollection<int> itemIds, ForecastParts parts) returns one ItemForecast per asked id, one batched query per call. ForecastParts is a closed choice naming today's five include shapes: CompletionAndStarts, CompletionAndItemStart (start rows with TeamId null only), Completion (start stays NotKnown), CompletionAndStartsWithoutHistograms, CompletionWithoutHistograms. Each choice returns exactly the rows the old include returned.
```

#### D3

```text
Write port IItemForecastStore (Modules/Forecasting/Application) and adapter ItemForecastStore (Modules/Forecasting/Adapters/Persistence), which also implements the reader. ConfirmForecastsAsOf moves there from FeatureRepository unchanged. The forecast round loads item rows via FeaturesWorkedOnBy (no forecasts), loads ItemForecasts tracked through the store, replaces them, and saves with one SaveChanges on the same scoped context at the same point (after TryMarkRunning). PortfolioForecastsUpdated then ForecastRoundFinished fire where they fire today, after the commit.
```

#### D4

```text
Cross-layer algebra. Domain: ItemForecast states = None | rows present; operations Replace, Completion, WhenWorkBegins, LikelihoodFor, LeafUnitsWithoutForecast; observations = the same values Feature answers today. Application/ports: ForecastsOf returns an ItemForecast for every asked id (never null, never missing); the store save commits all rows of the round or none. Adapter: EF query shape per ForecastParts; rows keep FeatureId/TeamId columns, FKs and cascades unchanged, no navigations to Feature or Team. Infrastructure: a round for an item the refresh removed mid-round is refused by the FK; the item's forecast is not written and the next round skips it.
```

#### D5

```text
Readers: FeatureDto, FeatureListDto, DeliveryWithLikelihoodDto take the ItemForecast as a constructor argument; FeatureForecastWindow.EndFor takes ItemForecasts; the 7 controllers (DeliveryRules, DeliverySources, Features, Forecast, PortfolioMetrics, TeamFeatureSizeMetrics, TeamMetrics) ask the port once per request, batched. Delivery, DeliveryCompletionForecast and DeliveryMetricValuesProjector receive IReadOnlyDictionary<int, ItemForecast>. WriteBackTriggerService asks the port; ForecastService's manual answer builds an ItemForecast in memory. Readers that load forecasts today and use none (Flow metrics, the refresh via FeatureWithReferenceId) do not call the port.
```

#### D6

```text
Navigations removed in feature A: Feature.Forecasts, Feature.StartForecasts, WhenForecast.Feature, StartForecast.Feature, WhenForecast.Team, StartForecast.Team. Each is re-mapped navigation-less (HasOne<T>().WithMany().HasForeignKey) with the same column, constraint and delete behaviour. Left for S13 feature B: FeatureWork.Team, Feature.Teams, Portfolio.Features. Left for S10: the other navigations.
```

#### D7

```text
Schema: expected none. NoPendingModelChangesTest decides in slice S5: no pending change means no migration; otherwise one empty-Up/Down migration through Create-Migration.ps1 (expand-only). InMemory cascades only tracked rows, so a test relying on the database cascade runs on relational SQLite. Test arrange edits seed forecasts through one builder helper keyed by item id; assertions and expected values never change. Exception in S3: the readers' constructors and the DTO and controller entry points change in S3 (they take the port or an ItemForecast), so the existing tests that build them take wiring-only edits in S3 (constructor arguments, sync-to-async awaits, a test double answering from the rows a Feature carries); assertions and expected values still never change. The seeding-helper arrange churn for the removed navigations stays in S5.
```

#### D8

```text
Claim-to-checker. C1 (NoRefreshConflict) and C2 (NoOrphanRows): Quint model docs/feature/story-6395-s13-aggregate-boundaries-in-persistence/design/refresh-forecast-writes.qnt, run by this design (quint verify NoError; mutant NAV_LOADED=true violates), DESIGN Pass, runtime DesignedNotBuilt; refinement by executable projections in the default suite on relational SQLite. C3 (reads byte-identical per ForecastParts): no model (no shared state, protocol or concurrency; the risk is EF query translation), checked by the S2 shape tests on the real provider. C4 (snapshot values unchanged): no model (no new snapshot writer), checked by a read-back test. TLA+ and Agda: not needed, no temporal or proof claim. Liveness: not applicable, no retry or scheduling step changes.
```

#### D9

```text
Deviation from the design record's rows A3/A4: the reader ratchet ReadersAskForTheForecastOfAnItemArchUnitTest is created in S3 with its list holding the non-API readers still open, and S4 shrinks that list to empty as a declared target; S4's own oracle is the relational round test. The S2 ratchet list shrink to [ItemForecastStore] is a declared target of S5. Each list shrinks in the slice that earns it and is never loosened; the host re-approves those two oracle files when the shrinking slice starts. Deviation from D5 (readers ask the port): in S3 the three delivery controllers (Deliveries, DeliveryRules, DeliverySources) do not ask the port; they take each Feature's forecast from the temporary Delivery.ItemForecastsOfItsFeatures() built from the rows the delivery read already loaded, until S4 moves Delivery to the port.
```

#### D10

```text
ItemForecast location and the transitional edge. The aggregate lives in Models/Forecast (see D1), so the Feature to ItemForecast delegate seam is an ordinary Models-to-Models reference and needs no transitional allowance: no pair entry in KernelRules.ModelsDoNotDependOnServices, no Feature entry on the Forecasting domain inbound list, and no permanent edge on the contracts rule (its list ContractsEdgesBeyondTheKernelAndOtherContracts stays empty, because Contracts may reach the kernel). The reader port IItemForecastReader stays in Modules/Forecasting/Contracts and returns ItemForecast from the kernel; later readers (API, Promises, Work Items, Delivery in Models) reach it through the port and the kernel only. The one logic owner stays ItemForecast, so nothing is duplicated. S2 undoes what S1 added for the Domain placement: it moves ItemForecast to Models/Forecast (a pure move commit), removes the pair entry from the kernel rule, the Feature entry from the inbound list and the catalogue blocker caused by that edge, and adds ItemForecast to the kernel catalogue as measured. Rejected: a Contracts read view duplicating the logic or moving the aggregate into Contracts (then Models reach a module, so a permanent kernel edge); a permanent edge on the contracts rule (a loosening); the port outside Contracts (readers would reach Forecasting's Application, a larger list).
```

#### D11

```text
Load shape during the move. A route that asks IItemForecastReader must not also load the forecast rows through its repository read. The existing reads keep their forecast includes untouched until S5, so the tests that pin today's includes (FeatureListReaderRelationalTest, the write-back tests, the forecast round, FeatureDependencyRendering) stay as they are. S3 adds NEW named forecast-less reads that only the moved routes call, over forecast-less siblings of WholeFeaturesWhere and ListRead. Route to read: feature list (FeatureListRows via FeatureListService) calls FeaturesOfPortfolioWithoutForecasts and FeaturesOfTeamWithoutForecasts; FeaturesController GetAll calls a forecast-less GetAll read and its by-ids route FeaturesWithIdsWithoutForecasts; TeamMetrics calls FeaturesWithRealWorkForTeamWithoutForecasts; PortfolioMetrics calls the WithoutForecasts variants of its five portfolio-state reads (EveryFeatureOfPortfolio, DoneFeaturesOfPortfolio, DoingOrDoneFeaturesOfPortfolio, ToDoOrDoingFeaturesOfPortfolio, ToDoDoingOrDoneFeaturesOfPortfolio); TeamFeatureSizeMetrics: the crafter names the read it calls by grep and gives it the same variant. Any other read a moved route calls gets the same variant under the same rule. Deliveries, DeliveryRules and DeliverySources do NOT ask the port in S3: Delivery.CalculateMetrics, TeamsWithoutForecast and the likelihoods still read Feature's forecast rows inside Delivery until S4, so a forecast-less delivery read would change answers and a port read on top would read every row twice. They keep the delivery reads and their includes; a temporary Delivery member ItemForecastsOfItsFeatures(), beside CompletionForecastsOfItsFeatures, builds each Feature's ItemForecast from the rows the delivery read already loaded, and the three controllers' DTOs take those. Delivery stays on the S3 readers list until S4, so no rule moves. S4 moves Delivery to the port and drops both temporary members. Nothing reads Feature's forecast rows under a new name beyond that one Delivery member. Guard: the moved-route load-shape support file (MovedRoutesLoadForecastRowsOnceScenarios.cs, path and name kept) drives the application-service port, not an HTTP host, and counts the IndividualSimulationResult rows materialised through CapturedMaterialisations per route family above, expecting each forecast row once; the two existing feature-list scenario classes stay in the S3 verification. The S2/S3 ratchets do not see which read a route calls and claim nothing about it. S4 moves the unmoved consumers (round, Promises, Work Items, write-back, Delivery) and removes ConfirmForecastsAsOf from FeatureRepository; it removes no include. S5 approach: once the navigations are gone, an including read and its WithoutForecasts sibling load the same rows, so S5 drops the forecast include from the original-named reads (GetById, GetAll, GetByPortfolioAsync, GetRecordableByPortfolio and the Feature and Portfolio reads), moves every caller of a WithoutForecasts sibling back to the original-named read, and deletes the siblings, so each read shape has one member, the interfaces return to their pre-feature shape, and the tests that pinned the includes move with them. Interface growth is only the named WithoutForecasts reads on IFeatureRepository. Known double read until S5: DeliveriesController.Archive loads the delivery with GetById, which still includes the forecast rows, and then asks the port for the same features, so Archive reads each forecast row twice until S5 drops the include from GetById; the moved-route load guard does not count Archive until then, and the S5 load guard covers it. Guard coverage limit (host-accepted): the load guard drives the application services, no host; DeliveryRules validate and DeliverySources preview are read inside their controllers with no application service and are not covered by the guard. Further S3 growth, temporary and removed in S5 with the including reads: IUnitReader.FindPortfolioWithoutForecasts (a growth of the OrganisationSetup contract, with its UnitReader adapter) and a forecast-less member on IFeatureListReader. The two temporary Delivery members are the instance ItemForecastsOfItsFeatures and the static ItemForecastsOf, and S4 drops both. The including portfolio-state reads in FeatureRepository have no production caller after S3; S5 deletes them. In API/APIHelpers.cs the original-named GetPortfolioByIdAnExecuteAction overloads stay and take their callers back; S5 deletes the WithoutForecasts overloads this feature added. Readers ratchet and the includes: the rule counts an Include(f => f.Forecasts) expression as a use of Feature's forecast members, and the includes stay until S5, so S4 shrinks the ratchet's list to [DeliveryRepository, FeatureRepository, PortfolioRepository], not to empty; S5 empties it when it removes the includes. No rule is loosened and no string-based Include is used. Delivery reads in S4: the delivery routes and handlers (DeliveryMetricSnapshotRecordingHandler, DeliveryForecastPublishingHandler and Service, the three delivery controllers) use forecast-less delivery reads on IDeliveryRepository (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts) and ask the port, so each forecast row is read once; the allowed interface growth now includes IDeliveryRepository, temporary, and S5 deletes the WithoutForecasts siblings after moving their callers to the original-named reads. The forecast round reads its Features without forecasts, so the dependency path (DependencyDecision, WhatTheForecastWaitsFor, DependencyFacts) takes the forecasts explicitly from the store's ForecastsToReplace.
```

#### D12

```text
The forecast reader port is Forecasting's published seam, so an edge into it has one owner, the contracts rule, and no per-module list names it. The Forecasting inbound rule (TheForecastingApplication_IsReachedFromOutsideOnly...) therefore exempts, by full type name, exactly the Forecasting types in the measured published set of ContextContractsMembership (compared both ways with the compiled closure), as it already exempts the events; the Contracts types that are not published (ILeafCapacityStore, CapacityStaging, LeafCapacityView, IForecastInputFingerprintStore) stay counted, and a made-up outside type reaching one of them still fails the rule. This follows the precedent that moved cross-context edges out of the module lists and the Organisation set-up decision that no downstream module list names an edge into set-up's Contracts. OtherOutsideTypesReachingTheApplication is not grown: it keeps its two-way comparison and its only-shrinks comment. The rule changes in S4, the slice where Promises first reaches the port, in the same commit as the edge. Rejected: listing the two Promises types (a loosening that gives the edge a second owner) and exempting the whole Contracts namespace (it would loosen the rule for unpublished types).
```

#### D13

```text
Earlier approvals meet S5. Removing the forecast navigations and members changes files that belong to earlier slices of this feature, so each of these approvals needs one narrow delta re-approval before the candidate close, and the edit in each is set-up or list only with assertions and expected values unchanged: the S1 oracle ForecastLogicLivesInForecastingArchUnitTest (Feature leaves its list of builders of the aggregated forecast), the S2 oracle ItemForecastReaderRelationalTest (rows seeded by item id through the store), the S2 support ForecastRowsAreReadThroughTheForecastStoreArchUnitTest (made-up offenders rewritten, see the decision on that rule) and the S3 support MovedRoutesLoadForecastRowsOnceScenarios (rows seeded through the store). The S3 oracle ReadersAskForTheForecastOfAnItemArchUnitTest is not re-approved: it is retired. ItemForecastStoreMaterialisationTest (an S3 target in the load-shape guard), the other test files, KernelCatalogue.cs, and ItemForecast.cs, which read the Team navigation of a row, are declared S5 targets; the set was measured by removing the members in a scratch checkout and compiling, then by running the suite on the committed removal.
```

#### D14

```text
Siblings are deleted, not kept. S5 moves every caller of a WithoutForecasts read that this feature added back to the original-named read and deletes those siblings; AllWithoutForecasts, OneWithoutForecasts and PortfoliosWithoutForecasts existed before this feature and stay. The production callers named as S5 targets are the metrics and features controllers, the portfolio and team metrics services, the forecast updater and forecast service, the in-progress resolution, the feature list service and its reader interface, the unit reader and its interface, the delivery rules and sources controllers and the two Promises handlers; their tests follow the same rule.
```

#### D15

```text
The start of an item depends on its state, so the split is by what is observed. Feature keeps the observed part: whether work has begun, and the day it began (the started date, else the created date). ItemForecast gains one method that takes the Feature and returns that observed start, or its own forecast start when work has not begun. Feature.WhenWorkBeginsAccordingTo(ItemForecast) goes, because it names ItemForecast, which the oracle for this slice forbids on an item. FeatureDto, FeatureListRowDto and WriteBackTriggerService call the ItemForecast method.
```

#### D16

```text
The dependency path asks the forecast port. Feature.CanBeForecast and the DependencyFacts.About overload that reads it are removed. FeatureDependencyRendering and DependencyRefreshReporter ask IItemForecastReader with CompletionWithoutHistograms for the features they judge, and call the one remaining IDependencyDecision.About that takes the forecasts, which takes over the optional place of each feature. IDependencyHonourPolicy and its CanBeForecast input are unchanged, so the honour policy and its tests do not move.
```

#### D17

```text
Known defect from the earlier slice that moved the features list route, not yet released. FeaturesController.GetAllFeatures judges dependencies on features read without their forecast rows and says every feature is loaded, so the dependency verdicts read Feature.CanBeForecast with no rows and every feature with remaining work counts as one that cannot be forecast. S5 fixes it through the decision above. S5 must prove it with one test in FeaturesControllerTest (an S5 target, not the frozen oracle) that fails on the commit before S5 and passes after: a feature with remaining work and a stored completion forecast is not judged as one that cannot be forecast.
```

#### D18

```text
The rule that the readers outside the API do not use the Feature's forecast members is retired in S5, and its file is deleted. Its subject, the forecast members of a Feature, no longer exists, so no type can use them and the compiler refuses any try. What it also watched is covered elsewhere and more strongly: the oracle of this slice makes an item name no forecast type and a forecast row hold no navigation to an item or a team, and the rule on forecast rows keeps every read of the stored rows inside the forecast store. Nothing it checked is lost: it named only types of Feature members, and no other item type or other member carries a forecast. Retiring it loosens no rule.
```

#### D19

```text
The rule that the forecast rows are read through the forecast store stays, with the list holding only the store. Its matcher named a navigation of Feature, which no longer exists, so it is rewritten to the shapes that can still reach the rows: asking the database context for a set of a row type (the completion rows, the start rows, the histogram rows or their common base type) and naming the histogram navigation of a row in an expression, which is what an include of histograms is. The made-up offenders are rewritten to those shapes, so a newcomer that reads the rows still fails and is named, and a type that only holds rows in memory is still not a reader.
```

### Constraints

#### K1

```text
Behaviour-free: forecast results byte-identical, API routes, DTO shapes, responses, E2E unchanged; FKs and cascades unchanged (deleting a Feature deletes its forecasts; Team delete still cascades start rows and nulls when-rows); events PortfolioForecastsUpdated then ForecastRoundFinished after the commit in the same order; DeliveryMetricSnapshot and the four Flow metrics snapshots keep their values and gain no reference; any schema change only through Create-Migration.ps1, expand-only; no ratchet list is loosened.
```

#### K2

```text
A Feature reached through the Portfolio or Delivery include carries no start rows today, so WhenWorkBegins answers NotKnown there; ForecastParts.Completion keeps that. Input bounds: item ids are the stored Feature ids (no bound beyond int); an empty id collection returns an empty result.
```

#### K3

```text
Ratchets are IL architecture tests in Lighthouse.Backend.Tests/Architecture with inline lists compared both ways (assert by the rule's failure naming the offender; a made-up offender per list position in a fixture namespace); each ratchet lands in the slice where its list shrinks. Tests follow the test-writing skill: backend scenarios drive the application-service port; port shape tests run on relational SQLite, Postgres parity under Integration/Containers; no nWave scenario tags. Default budgets apply; no derogation.
```

#### K4

```text
No allowance list is loosened for ItemForecast: the kernel rule, the Forecasting domain inbound list and the contracts edges list gain no entry, and entries S1 added for the Domain placement are removed in S2.
```

### Reuse

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:52

Extend

```text
Owns the item's own state and CanBeForecast; loses its forecast members and navigations in S5; delegates to ItemForecast in S1 to S4.
```

AggregatedWhenForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/AggregatedWhenForecast\.cs\:1

Reuse

```text
Completion distribution over rows is unchanged; only ItemForecast constructs it.
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:30

Extend

```text
Loses forecast includes and ConfirmForecastsAsOf; keeps item reads.
```

ForecastInputFingerprintStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastInputFingerprintStore\.cs\:1

Reuse

```text
Sibling Forecasting persistence adapter whose placement and registration in ForecastingModule ItemForecastStore follows; it owns another table, so it cannot own item forecast rows and the store is CreateNew.
```

### Impact

None.

### Agreement

IFeatureRepository \(forecast includes and ConfirmForecastsAsOf\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:108

Producer

Migrated

```text
ConfirmForecastsAsOf moves to IItemForecastStore in S4; the interface loses it.
```

IFeatureRepository \(forecast includes and ConfirmForecastsAsOf\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:362

Consumer

Migrated

```text
Calls the store instead of the repository from S4.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:52

Producer

Migrated

```text
Delegates to ItemForecast in S1; removed in S5.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

Feature forecast members \(Forecast\, WhenWorkBegins\, CompletionForecastFor\, StartForecastFor\, GetLikelhoodForDate\, TeamsWithoutForecast\)

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyHonourPolicy\.cs\:1

Consumer

Migrated

```text
Reads the forecast from an ItemForecast obtained through the port or passed in.
```

API wire shape\: FeatureDto\, FeatureListDto\, DeliveryWithLikelihoodDto JSON

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Producer

UnchangedCompatible

```text
Only the constructor argument changes; serialized shape and values are identical.
```

API wire shape\: FeatureDto\, FeatureListDto\, DeliveryWithLikelihoodDto JSON

Lighthouse\.Frontend\/src\:1

Consumer

UnchangedCompatible

```text
Frontend, CLI and MCP clients see the same JSON; no route or DTO change.
```

EF model and forecast table schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:270

Producer

UnchangedCompatible

```text
Navigations removed; same tables, columns, FKs and cascades. Snapshot text changes; NoPendingModelChangesTest decides whether an empty migration is owed.
```

EF model and forecast table schema

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/Migrations\:1

Consumer

UnchangedCompatible

```text
Sqlite and Postgres migrations apply to the same schema; expand-only guard stays green.
```

### Not applicable

contract_tests

```text
Producer and consumer of every changed contract live in one deployable and change in the same commit; the wire shape is pinned by the existing unmodified API and DTO tests, so the primary oracles cover them.
```

### Boundaries

```text
IItemForecastReader.ForecastsOf (Forecasting Contracts) for API and Promises readers; IForecastService and IForecastUpdater for the round
```

#### Driven ports

```text
IItemForecastStore (Forecasting Application)
```

```text
Controllers, Promises and Work Items readers -> Forecasting Contracts; ForecastService -> IItemForecastStore -> ItemForecastStore -> LighthouseAppContext rows; Feature names no forecast type; ItemForecast depends only on the Forecasting domain and the row types.
```

#### Failures

##### B2

```text
Forecast round saves for an item the refresh removed
```

Refusal

```text
The FK refuses the round's single SaveChanges, so nothing of that round is written; the item is gone for the next round, which skips it
```

### Observations

```text
ForecastsOf(ids, parts) as seen by a caller: per id, the completion rows, start rows and histograms for the chosen part
```

IReadOnlyDictionary\<int\, ItemForecast\>

```text
How the rows were fetched (query count, split query), and rows of parts the choice does not load.
```

### Equality

ItemForecast observations

```text
Two ItemForecasts are equal when, for the item and every leaf unit id, Completion, start rows, WhenWorkBegins and LikelihoodFor give the same values; identity of row objects is not compared.
```

### Constructors

ItemForecast\.None

None\(int itemId\) \-\> ItemForecast

ItemForecast\.Replace

Replace\(IEnumerable\<WhenForecast\>\, IEnumerable\<StartForecast\>\) \-\> void

### Laws

#### L1

```text
For every ForecastParts choice and every seeded set of items, ForecastsOf returns for each id exactly the rows the old include for that shape returned
```

Refinement

Adapter

ItemForecastStore

##### Treatment

Broad

###### Generator

```text
item count 0..5, each with 0..3 completion rows, 0..3 start rows (null and non-null TeamId), 0..3 histogram rows
```

5 items\, 3 rows per set

fixed seed recorded in the test\, replayable

###### Must include

```text
item with no rows
```

```text
start row with null TeamId
```

1

```text
drop items then rows; seeded manual halving
```

```text
Rows read by the retained old include query on the same context
```

```text
A choice that drops a start row or histogram, or loads start rows the old shape did not
```

##### Evidence

None.

#### L2

```text
Replace(w, s) then reading back gives exactly w and s; replacing twice with the same input equals replacing once
```

RoundTrip

Domain

ItemForecast

##### Treatment

Broad

###### Generator

```text
lists of 0..4 WhenForecast and 0..4 StartForecast with 0..3 histogram rows
```

4 per list

fixed replayable seed

###### Must include

```text
empty lists
```

2 replaces

```text
shorten lists
```

```text
Row lists compared with the input lists
```

```text
Replace that appends to old rows or loses a histogram
```

##### Evidence

None.

#### L3

```text
ItemForecast.None(id) answers every observation exactly as an empty row list does today
```

Algebraic

Domain

ItemForecast

##### Treatment

Finite

###### Cases

```text
No rows: Completion absent
```

```text
No rows: WhenWorkBegins NotKnown
```

```text
No rows: LikelihoodFor 0
```

```text
Closed finite domain: one empty state, three observations
```

##### Evidence

None.

#### L4

```text
No refresh failure is caused by forecast rows the round replaced (NoRefreshConflict) and no forecast row outlives its item (NoOrphanRows)
```

Invariant

Infrastructure

ItemForecastStore

##### Treatment

Finite

###### Cases

```text
Refresh read of an item in one context, round replaces forecasts in a second, refresh removes the item and saves: no DbUpdateConcurrencyException, rows gone
```

```text
Delete a Feature on relational SQLite: its forecast and histogram rows go
```

```text
Two concrete scenarios project the model; concurrency needs two contexts, not a generated domain
```

##### Evidence

docs\/feature\/story\-6395\-s13\-aggregate\-boundaries\-in\-persistence\/design\/refresh\-forecast\-writes\.qnt

### Refuted

None.

### Claims

#### C1

```text
A Feature load on the refresh path and a Portfolio load read no forecast rows
```

```text
Refresh and the forecast round share rows and conflict
```

Feature

```text
Any Feature or Portfolio load through the repositories
```

FeatureRepository

WorkItemService refresh

```text
No SELECT on the forecast tables in the EF command log for those loads
```

```text
A new Include of a forecast row type: held by the ratchets; Entry().Collection().Load(): no navigation exists to load
```

### States

Excluded

```text
A forecast row holding a navigation to Feature or Team; Feature naming a forecast type
```

ItemForecast

Admitted

```text
ItemForecast.None for an item with no rows
```

ItemForecast

Unknown

```text
Whether the refresh removes an item through a tracked save (model assumption; the KPI 13 overlap run decides)
```

ItemForecastStore

### Models

Quint

docs\/feature\/story\-6395\-s13\-aggregate\-boundaries\-in\-persistence\/design\/refresh\-forecast\-writes\.qnt

##### Properties

None.

##### Atoms

None.

##### Assumptions

```text
The refresh removes an item through a tracked save (not yet read in code; the KPI 13 overlap run discriminates)
```

```text
Bounded to 8 steps
```

##### Mutants

None.

### Closure

```text
ItemForecast read and written through ports
```

Safety

Pass

DesignedNotBuilt

```text
Model C1/C2 verified (quint verify NoError, mutants violated); removed navigations make a forecast row on a Feature load unrepresentable
```

##### Evidence

docs\/feature\/story\-6395\-s13\-aggregate\-boundaries\-in\-persistence\/design\/refresh\-forecast\-writes\.qnt

```text
ItemForecast read and written through ports
```

Inhabitation

Pass

DesignedNotBuilt

```text
ItemForecast.None and ForecastsOf build a value for every asked id, also with no rows
```

##### Evidence

None.

```text
ItemForecast read and written through ports
```

PublicReachability

Pass

DesignedNotBuilt

```text
Controllers and handlers -> IItemForecastReader.ForecastsOf -> Lighthouse.Backend/Lighthouse.Backend/Modules/Forecasting/Adapters/Persistence/ItemForecastStore.cs (to create); round -> ForecastService -> IItemForecastStore
```

##### Evidence

None.

```text
ItemForecast read and written through ports
```

Liveness

Pass

DesignedNotBuilt

```text
Not applicable: no retry, scheduling or fairness step changes; the round keeps its existing worker.
```

##### Evidence

None.

### Risks

#### Y1

Stressor

```text
Assumption negated: the refresh removes an item through a tracked save
```

```text
Refresh never fails on rows the round replaced
```

```text
Round refused by the FK for a removed item; its forecast is not written
```

```text
Orphan forecast row; refresh conflict on forecast rows
```

```text
Assumption unread in code; the KPI 13 overlap run (10 parallel runs, 0 failures) decides
```

ItemForecastStore

#### Y2

Bypass

```text
A reader keeps asking Feature for forecasts or a repository includes a forecast row type
```

```text
Readers see the forecast through the port
```

```text
Delegates until S5
```

```text
A forgotten reader seeing an empty list
```

```text
Navigation and members are removed in S5; ratchets list offenders until then
```

Feature

#### Y3

SinglePointOfFailure

```text
ItemForecastStore is the sole writer of forecast rows
```

```text
One SaveChanges per round, same events
```

```text
Round fails and the existing worker retries
```

```text
Half-written round saved
```

```text
Single transaction on the scoped context; fault injection stays out (no derogation)
```

ItemForecastStore

#### Y4

Stressor

```text
Second stressor set: Team deleted mid-round; Postgres instead of SQLite; reader asks for an id with no Feature
```

```text
Cascade and SetNull FKs unchanged; same rows on both providers; None for an unknown id
```

```text
No forecast for an unknown id
```

```text
Null ItemForecast or provider-dependent rows
```

```text
Walkthrough only: S2 shape tests on SQLite with Postgres parity; not executed here
```

ItemForecastStore

### Architectural tests

None.

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ItemForecast\.cs

Create

```text
Aggregate root holding the item's forecast rows and the moved forecast logic
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Forecast members become one-line delegates; CanBeForecast stays
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs

Create

```text
Unit tests of the moved logic move here
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs

Extend

```text
Moved logic tests move to ItemForecastTest; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs

Extend

```text
Moved logic tests move to ItemForecastTest; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs

Extend

```text
Moved logic tests move to ItemForecastTest; arrange only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelRules\.cs

Extend

```text
Exact-type entry for the transitional Feature to ItemForecast edge, never a namespace; reverted probe shows an unlisted offender still caught
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs

Extend

```text
Exact-type entry for the transitional Feature to ItemForecast edge, never a namespace; reverted probe shows an unlisted offender still caught
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

Extend

```text
Exact-type entry for the transitional Feature to ItemForecast edge, never a namespace; reverted probe shows an unlisted offender still caught
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Exact-type entry for the transitional Feature to ItemForecast edge, never a namespace; reverted probe shows an unlisted offender still caught
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastLogicLivesInForecastingArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ItemForecastTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicRatchetFixtures\.cs

None.

None.

#### Public oracle

```text
Run the IL architecture rule over the production assembly: which types construct AggregatedWhenForecast, plus the moved logic cases through ItemForecast (completion, WhenWorkBegins, likelihood, None)
```

```text
Only ItemForecast constructs AggregatedWhenForecast; the inline list is [Feature] until Feature's delegates stop constructing it, and the rule's failure names any other offender; ItemForecast answers every moved case exactly as Feature did
```

```text
A made-up type in a fixture namespace that constructs AggregatedWhenForecast is not named by the rule; or an ItemForecast case differs from the old Feature answer
```

##### Promises

P1

P2

#### Prefactoring

```text
L4 extract: move the forecast logic of Feature (Forecast, WhenWorkBegins, StartForecastFor, CompletionForecastFor, HasForecastRowFor, GetLikelhoodForDate, SetFeatureForecasts, SetStartForecasts, TeamsWithoutForecast) and its unit tests into the new ItemForecast and ItemForecastTest as a refactor(forecasting) move commit before the delegates edit; Feature.cs holds one type, so no split
```

```text
Every Feature forecast answer is unchanged; delegates keep the public members
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureWhenWorkBeginsTest|FullyQualifiedName~FeatureMissingForecastRowTest|FullyQualifiedName~FeatureUnknownForecastTest"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ForecastFingerprint\.cs\:1

CreateNew

```text
No candidate owns an item's forecast rows and rules: Feature holds them today and ForecastFingerprint is per-Portfolio inputs, so the cohesive owner is a new aggregate next to its Forecasting domain peers.
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ItemForecast\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

FeatureMissingForecastRowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureUnknownForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureWhenWorkBeginsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ItemForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

KernelRules

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelRules\.cs\:23

Extend

```text
Owner of the Models-versus-core rule; gains an optional exact-type allowance rather than a second rule
```

ModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs\:99

Extend

```text
Passes the one allowed edge to the existing rule
```

OutsideTypesReachingTheDomain

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:101

Extend

```text
Existing inbound list for the Forecasting domain; one exact entry added
```

KernelBlocker

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:197

Extend

```text
Existing catalogue row for AggregatedWhenForecast gets the blocker the compiled code measures
```

##### Impact

domain type

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:52

Changed

```text
Forecast logic moves out; members delegate.
```

unit test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs\:1

Migrated

```text
Logic tests move to ItemForecastTest with their code.
```

consumer\: every reader of Feature forecast members

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:25

UnchangedCompatible

```text
Delegates keep the public members until S3 and S4 migrate each reader.
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Domain\/ItemForecast\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

architecture rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelRules\.cs\:23

Changed

```text
Optional exact-type allowance list, default empty; other callers and the fixture rule tests unchanged.
```

architecture rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs\:99

Changed

```text
Passes the single transitional edge.
```

architecture rule

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:101

Changed

```text
Inbound list gains Feature until S5.
```

kernel catalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:197

Changed

```text
AggregatedWhenForecast row claims the Shared blocker as measured.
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

###### T1

```text
Only ItemForecast builds AggregatedWhenForecast (list [Feature] until S3 to S5 remove the delegates' construction), both directions
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastLogicLivesInForecastingArchUnitTest"
```

##### Contract tests

None.

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IItemForecastReader\.cs

Create

```text
Batched named read port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastParts\.cs

Create

```text
Closed choice naming the five include shapes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IItemForecastStore\.cs

Create

```text
Write port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs

Create

```text
Adapter implementing reader and store over LighthouseAppContext
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs

Extend

```text
Register the reader and the store
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Create

```text
Pure move of the aggregate from Modules/Forecasting/Domain into the kernel namespace beside its rows
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Namespace using follows the move; no behaviour change
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs

Extend

```text
Namespace using follows the move; assertions untouched
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

Extend

```text
Approved S1 oracle: its ItemForecastType constant names the new full type name; one line, needs re-approval
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelRules\.cs

Extend

```text
Remove the pair entry S1 added; the allowance list is back to its earlier content
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs

Extend

```text
Stop passing the Feature to ItemForecast pair
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

Extend

```text
Remove the Feature entry S1 added to the inbound list
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Add the ItemForecast owned row as measured and drop the blocker that only the removed edge caused
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ItemForecastReaderRelationalTest|FullyQualifiedName~ForecastRowsAreReadThroughTheForecastStoreArchUnitTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs

None.

None.

#### Public oracle

```text
On relational SQLite, seed items with completion rows, start rows (null and non-null TeamId) and histograms; call IItemForecastReader.ForecastsOf(ids, parts) for each ForecastParts value, and read the same items with the retained old include shape of FeatureRepository, PortfolioRepository and DeliveryRepository
```

```text
For every ForecastParts choice the port returns per id exactly the rows the old include returned (same completion rows, start rows, histograms; Completion leaves start NotKnown; CompletionAndItemStart loads only the item-level start row); an id with no rows returns ItemForecast.None; one batched call for many ids
```

```text
A choice that omits a start row or histogram, loads start rows the old shape did not, returns null for an id, or issues one query per id
```

##### Promises

P1

P2

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

ItemForecastStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/LeafCapacityStore\.cs\:1

CreateNew

```text
LeafCapacityStore and ForecastInputFingerprintStore own other tables; no store owns the item forecast rows, and the include shapes live in Feature and Portfolio repositories that must lose them.
```

ItemForecastStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

IItemForecastStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IItemForecastStore\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

ForecastParts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastParts\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

IItemForecastReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IItemForecastReader\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

ForecastingModule

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

CreateNew

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Extend

```text
The moved aggregate: the Domain file is removed and its content lives at the new location
```

Feature

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

ItemForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

ForecastLogicLivesInForecastingArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

KernelRules

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelRules\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

ModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

ForecastingModuleBoundariesArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
Same owner and responsibility; moved or edited in place, no second implementation
```

##### Impact

composition root

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/ForecastingModule\.cs\:17

Changed

```text
Registers IItemForecastReader and IItemForecastStore.
```

module architecture tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:1

UnchangedCompatible

```text
New types sit in the existing Contracts, Application and Adapters/Persistence folders the layout rules already allow.
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IItemForecastStore\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/ForecastParts\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Contracts\/IItemForecastReader\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelRules\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleBoundariesArchUnitTest\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

ItemForecast location

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
Follows the move of ItemForecast into Models/Forecast; behaviour unchanged
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
S2 only adds files and one registration line; the only touched existing file, ForecastingModule.cs, holds one type, so there is nothing to move or split.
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

###### T2

```text
Only FeatureRepository, PortfolioRepository, DeliveryRepository and ItemForecastStore name or include the forecast row sets; the list is compared both ways, no newcomer
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastRowsAreReadThroughTheForecastStoreArchUnitTest"
```

##### Contract tests

None.

### S3

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Ask the forecast port once per request, or take the ItemForecast as an argument
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListParentDto\.cs

Create

```text
Type split out of its multi-type file before the edit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListActiveWorkDto\.cs

Create

```text
Type split out of its multi-type file before the edit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Create

```text
Type split out of its multi-type file before the edit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureLikelihoodDto\.cs

Create

```text
Type split out of its multi-type file before the edit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

Extend

```text
Arrange only: pass the ItemForecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Arrange only: pass the ItemForecast
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
Transitional CompletionForecastsOfItsFeatures keeps Delivery's readers working until S4 passes the forecasts in
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

```text
Gains LikelihoodOn so Feature's delegate and the readers ask the one owner
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

```text
Follows the changed DTO and Delivery entry points; same values
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListController\.cs

Extend

```text
Follows the changed FeatureListRows and DTO entry points; same response
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsCarriedByTheFeatures\.cs

Create

```text
Test double: a fake IItemForecastReader answering from the rows a Feature carries, so existing tests keep their arrange
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowBeyondTheHorizonTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Wiring only: constructor arguments, sync-to-async awaits; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs

Extend

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

```text
Gains FindPortfolioWithoutForecasts for the moved routes; temporary, removed in S5
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

```text
Implements FindPortfolioWithoutForecasts
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs

Extend

```text
Forecast-less read member for the feature list; temporary, removed in S5
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs

Extend

```text
Store fix for the doubled histogram materialisation (no tracking with split query); results unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs

Extend

```text
Wiring-only edit forced by the changed Feature delegates; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs

Extend

```text
Pins the store's single materialisation of forecast rows
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAskForTheForecastOfAnItemArchUnitTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureDtoTest|FullyQualifiedName~DeliveryWithLikelihoodDtoTest|FullyQualifiedName~FeatureListReaderRelationalTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~Slice03FeaturesListReadsScenarios|FullyQualifiedName~Slice04OneListPerOwnerScenarios"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~MovedRoutesLoadForecastRowsOnceScenarios"
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

None.

None.

#### Public oracle

```text
Run the IL rule over the production assembly for types that use Feature's forecast members, and call the feature, feature list, delivery and metrics endpoints through the existing API and DTO tests
```

```text
No type in the API namespace uses Feature's forecast members; the inline list holds the non-API readers still open (S4), compared both ways with a made-up offender per position; FeaturesController, the feature list, TeamMetrics, PortfolioMetrics and TeamFeatureSizeMetrics ask the forecast port; the three delivery controllers take each Feature's forecast from the temporary Delivery.ItemForecastsOfItsFeatures() until S4; every API response is byte-identical to before. Batching stays with the S2 port shape tests and the port's batched signature
```

```text
A controller or DTO that still reads Feature's forecast members is named by the rule; a changed response value fails the existing unmodified API and DTO tests
```

##### Promises

P1

P2

#### Prefactoring

```text
L4 split-now, as a separate commit before the behaviour change: FeatureListDto.cs holds FeatureListDto, FeatureListParentDto, FeatureListActiveWorkDto and FeatureListRowDto (not variants of one sum type), so FeatureListParentDto, FeatureListActiveWorkDto and FeatureListRowDto each move to a file named after the type; DeliveryWithLikelihoodDto.cs holds DeliveryWithLikelihoodDto and FeatureLikelihoodDto, so FeatureLikelihoodDto moves to its own file. FeatureDto.cs, FeatureListRows.cs, FeatureForecastWindow.cs, the seven controllers and Feature.cs each hold one type: not applicable, nothing moves. Follow-up: constructor arguments change in the edit commit
```

```text
DTO type names, namespaces, JSON shape and values unchanged; no ILogger category involved
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~FeatureDtoTest|FullyQualifiedName~DeliveryWithLikelihoodDtoTest"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureLikelihoodDto\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

FeatureListActiveWorkDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListActiveWorkDto\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

FeatureListDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureListParentDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListParentDto\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

FeatureListRows

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

TeamFeatureSizeMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

TeamMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureForecastWindow

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Extend

```text
Existing owner edited in place: Transitional CompletionForecastsOfItsFeatures keeps Delivery's readers working until S4 passes the forecasts in
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Extend

```text
Existing owner edited in place: Gains LikelihoodOn so Feature's delegate and the readers ask the one owner
```

DeliveryMetricValuesProjector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:1

Extend

```text
Existing owner edited in place: Follows the changed DTO and Delivery entry points; same values
```

FeatureListController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListController\.cs\:1

Extend

```text
Existing owner edited in place: Follows the changed FeatureListRows and DTO entry points; same response
```

ForecastsCarriedByTheFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsCarriedByTheFeatures\.cs\:1

CreateNew

```text
No existing double answers the new port from a Feature's rows; the real store is a relational concern of S2
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureDtoStartForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureListControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureListRowsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeaturesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveryJointForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureForecastWindowBeyondTheHorizonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowBeyondTheHorizonTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureForecastWindowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Extend

```text
Existing test edited in place for wiring only
```

FeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Extend

```text
Existing owner of the read; gains a forecast-less variant instead of a new reader
```

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Extend

```text
Existing owner of the read; gains a forecast-less variant instead of a new reader
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Extend

```text
Existing owner of the read; gains a forecast-less variant instead of a new reader
```

IPortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs\:1

Extend

```text
Existing owner of the read; gains a forecast-less variant instead of a new reader
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Extend

```text
Existing owner edited in place: Gains FindPortfolioWithoutForecasts for the moved routes; temporary, removed in S5
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Extend

```text
Existing owner edited in place: Implements FindPortfolioWithoutForecasts
```

IFeatureListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Extend

```text
Existing owner edited in place: Forecast-less read member for the feature list; temporary, removed in S5
```

ItemForecastStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs\:1

Extend

```text
Existing owner edited in place: Store fix for the doubled histogram materialisation (no tracking with split query); results unchanged
```

FeatureWhenWorkBeginsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs\:1

Extend

```text
Existing owner edited in place: Wiring-only edit forced by the changed Feature delegates; assertions unchanged
```

ItemForecastStoreMaterialisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Extend

```text
Existing owner edited in place: Pins the store's single materialisation of forecast rows
```

##### Impact

API controllers and DTOs

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Changed

```text
Take forecasts from the port; response unchanged.
```

DTO tests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Migrated

```text
Arrange passes the ItemForecast; assertions untouched.
```

Lighthouse\-Clients\, frontend\, E2E

Lighthouse\.Frontend\/src\:1

UnchangedCompatible

```text
Same routes and JSON.
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureLikelihoodDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListActiveWorkDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListParentDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListRows\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamFeatureSizeMetricsController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/TeamMetricsController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

production file

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Changed

```text
Transitional CompletionForecastsOfItsFeatures keeps Delivery's readers working until S4 passes the forecasts in; behaviour unchanged
```

production file

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Changed

```text
Gains LikelihoodOn so Feature's delegate and the readers ask the one owner; behaviour unchanged
```

production file

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:1

Changed

```text
Follows the changed DTO and Delivery entry points; same values; behaviour unchanged
```

production file

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeatureListController\.cs\:1

Changed

```text
Follows the changed FeatureListRows and DTO entry points; same response; behaviour unchanged
```

test double

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsCarriedByTheFeatures\.cs\:1

Changed

```text
New support for wiring-only test edits
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowBeyondTheHorizonTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed reader constructors
```

API controller

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/ForecastController\.cs\:1

UnchangedCompatible

```text
Not an S3 target: it never read Feature's forecast members and only uses the WhenForecast overload of FeatureForecastWindow.EndFor.
```

repository read shape

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5; the rows other consumers see are unchanged
```

repository read shape

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Changed

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5; the rows other consumers see are unchanged
```

repository read shape

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Changed

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5; the rows other consumers see are unchanged
```

repository read shape

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs\:1

Changed

```text
Forecast-less read shape for the reads a moved route calls; the including shape stays for unmoved consumers until S4 and S5; the rows other consumers see are unchanged
```

cross\-module contract

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Changed

```text
Gains FindPortfolioWithoutForecasts for the moved routes; temporary, removed in S5
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Changed

```text
Implements FindPortfolioWithoutForecasts
```

reader interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Changed

```text
Forecast-less read member for the feature list; temporary, removed in S5
```

adapter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs\:1

Changed

```text
Store fix for the doubled histogram materialisation (no tracking with split query); results unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs\:1

Migrated

```text
Wiring-only edit forced by the changed Feature delegates; assertions unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Changed

```text
Pins the store's single materialisation of forecast rows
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

###### T3

```text
Production types outside the allowed list do not use Feature's forecast members; API entries removed; list compared both ways
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAskForTheForecastOfAnItemArchUnitTest"
```

##### Contract tests

None.

### S4

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryCompletionForecast\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyHonourPolicy\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/IDependencyHonourPolicy\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IItemForecastStore\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
Ask the port or write through the store; ConfirmForecastsAsOf moves
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryForecastRow\.cs

Create

```text
Type split out of its multi-type file before the edit
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValues\.cs

Create

```text
Type split out of its multi-type file before the edit
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

Extend

```text
Shrink the reader ratchet list to empty; never loosened
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs

Extend

```text
Moves with ConfirmForecastsAsOf to call the store; assertions untouched
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
Drops the temporary Delivery member and asks the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
Drops the temporary Delivery member and asks the port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsKeptOnTheFeatures\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/NothingWaitsForAnything\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/WaitsHandedStraightToTheForecast\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyDecision\.cs

Extend

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyDecision\.cs

Extend

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/WhatTheForecastWaitsFor\.cs

Extend

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IWhatTheForecastWaitsFor\.cs

Extend

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
Forecast-less delivery reads (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts); temporary, S5 removes the including reads
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs

Extend

```text
Forecast-less delivery reads (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts); temporary, S5 removes the including reads
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs

Extend

```text
The published-set list of Forecasting gains Seed entries ForecastParts and IItemForecastReader, because Promises' two readers now ask the forecast reader port in Forecasting's Contracts. The list is compared both ways with the measured closure; the rule is unchanged.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs

Extend

```text
The Forecasting inbound rule changes: it exempts, by full type name, the Forecasting types of the measured published set beside the events, so the Promises readers reach the port by right; unpublished Contracts types stay counted. OtherOutsideTypesReachingTheApplication is not grown. Gains one fixture test (an outside type reaching an unpublished Contracts type still fails, one reaching a published type passes) with its made-up types in the file's existing fixture namespaces.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs

Extend

```text
WhatTheOtherContextsReach gains Forecasting:ForecastParts and Forecasting:IItemForecastReader, the two Forecasting contract types Promises now reaches; the failure message counts five Forecasting types. The list is still compared with the published set both ways.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs

Extend

```text
WithoutTheEvents gains a sibling that also leaves out the published types of a context, read from ContextContractsMembership.Entries as full names; the shared rule helper is the one place that builds such exemptions.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Create

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/PortFixtures\/PortFixtureLifetimes\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsOfTheFeaturesItIsShown\.cs

Create

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastRoundWritesThroughTheStoreRelationalTest"
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAskForTheForecastOfAnItemArchUnitTest|FullyQualifiedName~ForecastServiceTest|FullyQualifiedName~DeliveryCompletionForecastTest|FullyQualifiedName~DomainEventHandlerOrderPinTest|FullyQualifiedName~ForecastConfirmationRepositoryRelationalTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

None.

None.

None.

#### Public oracle

```text
On relational SQLite, run a forecast round through ForecastUpdater for a Portfolio and confirm forecasts through the store; read DeliveryMetricSnapshot and Flow metrics snapshot rows seeded before the round; run the readers ratchet over the production assembly
```

```text
Rows are written through IItemForecastStore with one SaveChanges after TryMarkRunning; PortfolioForecastsUpdated then ForecastRoundFinished fire after the commit in that order; ConfirmForecastsAsOf on the store gives the rows it gave on the repository; seeded snapshot values read back unchanged; the readers ratchet list is [DeliveryRepository, FeatureRepository, PortfolioRepository], compared both ways
```

```text
A round that saves per item, fires an event before the commit or in another order, a ConfirmForecastsAsOf result that differs, a changed snapshot value, or a reader outside those three repositories still using Feature's forecast members
```

##### Promises

P1

P2

#### Prefactoring

```text
L4 split-now plus move, as separate commits before the behaviour change: DeliveryCompletionForecast.cs holds DeliveryForecastRow and DeliveryCompletionForecast (not sum-type variants), so DeliveryForecastRow moves to its own file; DeliveryMetricValuesProjector.cs holds DeliveryMetricValues and DeliveryMetricValuesProjector, so DeliveryMetricValues moves to its own file; ConfirmForecastsAsOf moves from FeatureRepository to ItemForecastStore (refactor(forecasting) move commit, then the edit commit changes its callers). The other touched production files hold one type: not applicable. Follow-up: the Delivery readers take forecasts as an argument
```

```text
Type names, namespaces, bulk-update statement and its results unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ForecastConfirmationRepositoryRelationalTest|FullyQualifiedName~DeliveryCompletionForecastTest|FullyQualifiedName~DeliveryMetricValuesProjectorTest"
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Delivery

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryCompletionForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryCompletionForecast\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryForecastRow

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryForecastRow\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ItemForecastStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

IItemForecastStore

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IItemForecastStore\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryForecastPublishingService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryMetricValues

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValues\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

DeliveryMetricValuesProjector

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryForecastPublishingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryMetricSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DependencyFacts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DependencyHonourPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyHonourPolicy\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

IDependencyHonourPolicy

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/IDependencyHonourPolicy\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ReadersAskForTheForecastOfAnItemArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs\:1

CreateNew

```text
No existing type owns this responsibility; new file placed per the module layout
```

ForecastConfirmationRepositoryRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Extend

```text
Already saves the round; keeps its place and transaction and writes through the store.
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
Existing owner edited in place: Drops the temporary Delivery member and asks the port
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Extend

```text
Existing owner edited in place: Drops the temporary Delivery member and asks the port
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
Existing owner edited in place: Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Extend

```text
Existing owner edited in place: Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Extend

```text
Existing owner edited in place: Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
Existing owner edited in place: Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Extend

```text
Existing owner edited in place: Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

ForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

SharedClockBaselineFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

RealityCheckWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastedStartDateAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

StartForecastWallClockProbe

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastInputFingerprintAcrossProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastDrawCoordinatesTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastInputFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastServiceSchedulerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

OnePortfolioForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastsKeptOnTheFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsKeptOnTheFeatures\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

NothingWaitsForAnything

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/NothingWaitsForAnything\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

WaitsHandedStraightToTheForecast

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/WaitsHandedStraightToTheForecast\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

FeatureRepositoryDoubles

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

DependencyDecision

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyDecision\.cs\:1

Extend

```text
Same owner, edited in place or split out: The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

IDependencyDecision

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyDecision\.cs\:1

Extend

```text
Same owner, edited in place or split out: The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

WhatTheForecastWaitsFor

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/WhatTheForecastWaitsFor\.cs\:1

Extend

```text
Same owner, edited in place or split out: The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

IWhatTheForecastWaitsFor

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IWhatTheForecastWaitsFor\.cs\:1

Extend

```text
Same owner, edited in place or split out: The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

RealityCheckOnAWebHost

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

RefinementNeedAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastWhileItUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

SkipUnchangedForecastsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

ForecastRoundsKeepTheirRefreshLogEntryTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

SeededForecastsStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

UnitReadsItsSubsetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

UpgradeFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Extend

```text
Same owner, edited in place or split out: Wiring only: composes or seeds the forecast store; assertions unchanged
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Extend

```text
Same owner, edited in place or split out: Forecast-less delivery reads (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts); temporary, S5 removes the including reads
```

IDeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs\:1

Extend

```text
Same owner, edited in place or split out: Forecast-less delivery reads (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts); temporary, S5 removes the including reads
```

Entries

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:44

Extend

```text
The one inline published-set list; it gains two Seed entries for the Forecasting reader port. No second list.
```

TheForecastingApplication\_IsReachedFromOutsideOnlyByTheApiTheCompositionRootRefinementAndTheListedTypes

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:191

Extend

```text
The one inbound rule for Forecasting's Application and Contracts; it takes the published-set exemption. No second rule or list.
```

WhatTheOtherContextsReach

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:19

Extend

```text
The one inline list of what other contexts reach in FlowMetrics and Forecasting; it gains two entries. No second list.
```

WithoutTheEvents

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs\:84

Extend

```text
Existing exemption helper for events; the published-type exemption is built beside it from the same prefix, so one mechanism.
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:1

CreateNew

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryJointForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

RealityCheckAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

RefinementAtThePortTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

PortFixtureLifetimes

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/PortFixtures\/PortFixtureLifetimes\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

AggregatedBeyondTheHorizonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryCompletionForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

FeatureForecastWindowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

InstanceDayAnchorEntityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryForecastPublishingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Extend

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

ForecastsOfTheFeaturesItIsShown

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsOfTheFeaturesItIsShown\.cs\:1

CreateNew

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

DeliveryWithLikelihoodDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

FeatureForecastWindow

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs\:1

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

IWriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:1

Extend

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

##### Impact

forecast round write path

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:120

Changed

```text
Writes ItemForecasts through the store; same SaveChanges point and events.
```

Promises readers

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValuesProjector\.cs\:47

Changed

```text
Take forecasts as IReadOnlyDictionary<int, ItemForecast>.
```

repository interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:108

Changed

```text
ConfirmForecastsAsOf removed; callers migrated to the store.
```

event handler order

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DomainEventHandlerOrderPinTest\.cs\:1

UnchangedCompatible

```text
Events and handler order do not change.
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Delivery\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryCompletionForecast\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/DeliveryForecastRow\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStore\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/IItemForecastStore\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryForecastPublishingService\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/DeliveryMetricValues\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyHonourPolicy\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/IDependencyHonourPolicy\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Changed

```text
Drops the temporary Delivery member and asks the port
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Changed

```text
Drops the temporary Delivery member and asks the port
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Changed

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Changed

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Changed

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Changed

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

controller or its test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Changed

```text
Arrange follows the controller: no temporary Delivery member, the port answers; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/ForecastWallClockProbe\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckWallClockProbe\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/StartForecastWallClockProbe\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastInputFingerprintAcrossProvidersTests\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastDrawCoordinatesTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceSchedulerTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/OnePortfolioForecast\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsKeptOnTheFeatures\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/NothingWaitsForAnything\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/WaitsHandedStraightToTheForecast\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyDecision\.cs\:1

Changed

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyDecision\.cs\:1

Changed

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/WhatTheForecastWaitsFor\.cs\:1

Changed

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Contracts\/IWhatTheForecastWaitsFor\.cs\:1

Changed

```text
The round reads Features without forecasts, so the dependency path takes the forecasts explicitly
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckOnAWebHost\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementNeedAcceptanceTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/ForecastRoundsKeepTheirRefreshLogEntryTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/Forecasting\/SeededForecastsStayTheSameTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Migrated

```text
Wiring only: composes or seeds the forecast store; assertions unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Changed

```text
Forecast-less delivery reads (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts); temporary, S5 removes the including reads
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs\:1

Changed

```text
Forecast-less delivery reads (GetByPortfolioWithoutForecasts, GetRecordableByPortfolioWithoutForecasts); temporary, S5 removes the including reads
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembership\.cs\:56

Changed

```text
Two Seed entries added for the new Promises-to-Forecasting contract edge; the both-ways comparison against the compiled closure stays strict.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastingModuleBoundariesArchUnitTest\.cs\:109

Changed

```text
The rule's front-door pattern changes to leave out the published Forecasting types; the list and its comparison are unchanged; the fixture proves an unpublished Contracts type is still counted.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsAndForecastingPublishTheirContractsArchUnitTest\.cs\:19

Changed

```text
Two entries added in sort order and the message wording updated; no rule loosened.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ModuleRules\.cs\:84

Changed

```text
Adds one helper; existing callers of WithoutTheEvents keep their behaviour.
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastRealityCheck\/RealityCheckAtThePortTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/Refinement\/RefinementAtThePortTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/PortFixtures\/PortFixtureLifetimes\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsOfTheFeaturesItIsShown\.cs\:1

Changed

```text
Moves to the forecast port in S4 (reads or arranges forecasts through IItemForecastReader or the store instead of the Feature navigations)
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/DeliveryWithLikelihoodDto\.cs\:1

Changed

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/FeatureForecastWindow\.cs\:1

Changed

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Changed

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/IWriteBackTriggerService\.cs\:1

Changed

```text
Changed by the S4 move of Delivery and the write-back readers to the forecast port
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

###### T4

```text
Readers ratchet list shrinks to [DeliveryRepository, FeatureRepository, PortfolioRepository], the types that still Include Feature's forecast navigations until S5; no other production type outside the port, ItemForecast and the store uses Feature forecast members; both directions
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAskForTheForecastOfAnItemArchUnitTest"
```

##### Contract tests

None.

### S5

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/WhenForecast\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/StartForecast\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs

Extend

```text
Remove forecast navigations, includes and delegates; FKs and cascades re-mapped without navigations
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs

Extend

```text
The matcher and the made-up offenders are rewritten to the shapes that still reach the rows (a set of a row type asked from the context, the histogram navigation of a row named in an expression); the list stays the store alone
```

ARCHITECTURE\.md

Extend

```text
Section 4: forecast of an item aggregate and port
```

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md

Extend

```text
Glossary term forecast of an item; Forecasting aggregate
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice02StopEndsAForecastScenarios\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice05CancelAllScenarios\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/Slice02ConfirmedNowScenarios\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04StopARefreshSpecifications\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Story6055ActivityNamesTheWorkScenarios\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Story6055ActivityNamesTheWorkSpecifications\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UpdateControllerTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowBeyondTheHorizonTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastBeyondTheHorizonTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/DatabaseMaintenanceGateTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/CancelAllWhileWorkIsAdmittedTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/UpdateQueueServiceTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RoundWriteBackDuringDatabaseMaintenanceTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/OrphanedFeatureCleanupServiceTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

Extend

```text
Arrange only: seed forecasts through the store helper; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsArrangedForTheFeatures\.cs

Extend

```text
The double the arranges go through, renamed by the S5 work (per-instance rows for in-memory arranges); the older name no longer exists
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs

Extend

```text
Arrange only: seeds forecasts through the store or the port instead of Feature's forecast members; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs

Extend

```text
Arrange only: seeds forecasts through the store or the port instead of Feature's forecast members; assertions unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs

Extend

```text
Remove the including reads and their interface members with the forecast includes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs

Extend

```text
Remove the including reads and their interface members with the forecast includes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs

Extend

```text
Remove the including reads and their interface members with the forecast includes
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs

Extend

```text
S5 keeps the original-named GetPortfolioByIdAnExecuteAction overloads and moves their callers back to them; it deletes only the WithoutForecasts overloads this feature added
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/ApiHelpersTest\.cs

Extend

```text
Tests of the deleted overloads go with them
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs

Extend

```text
S5 moves this caller from the forecast-less or including delivery read to the one remaining read of its shape (Archive and the free-tier count in the controller; GetRecordableByPortfolio in the updater), so no route reads forecast rows twice
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs

Extend

```text
S5 moves this caller from the forecast-less or including delivery read to the one remaining read of its shape (Archive and the free-tier count in the controller; GetRecordableByPortfolio in the updater), so no route reads forecast rows twice
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftDeliveryIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/MultiTeamJointForecastDeliveryIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedWhenForecastTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastWorkerBoundTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs

Extend

```text
S5 removes the navigations of the forecast rows: this reader of the Team of a row changes to read the TeamId the row already holds
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/InProgressFeatureResolution\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyDecision\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyDecision\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/FeatureDependencyRendering\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/InProgressFeatureResolutionTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/FeatureDependencyRenderingTest\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyRefreshReporter\.cs

Extend

```text
D16: the reporter reads forecasts from the async port, so ReportOn returns Task and WorkItemService awaits it; behaviour unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs

Extend

```text
D16: the reporter reads forecasts from the async port, so ReportOn returns Task and WorkItemService awaits it; behaviour unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

Extend

```text
Feature leaves the list of types that build the aggregated forecast; list edit only
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs

Extend

```text
The measured blockers of the rows that lost their navigations changed; the catalogue entries follow the measurement
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice05LighterRoundsScenarios\.cs

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice01WalkingSkeletonScenarios\.cs

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice01ForecastRoundsRunOnTheirOwnThreadsScenarios\.cs

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice03FeaturesListReadsScenarios\.cs

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice04OneListPerOwnerScenarios\.cs

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsKeptOnTheFeatures\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsOfTheFeaturesItIsShown\.cs

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ItemsHoldNoForecastArchUnitTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ItemsHoldNoForecastArchUnitTest|FullyQualifiedName~ForecastRowsAreNotLoadedUnlessAskedRelationalTest|FullyQualifiedName~NoPendingModelChangesTest|FullyQualifiedName~ForecastRowsAreReadThroughTheForecastStoreArchUnitTest"
pwsh Lighthouse.Backend/Test-Fast.ps1
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

None.

None.

#### Public oracle

```text
Run the IL rule over the production assembly (Feature members, forecast row navigations); on relational SQLite with the EF command log, load a Feature on the refresh path (FeatureWithReferenceId) and load a Portfolio by id, then ask the reader port; load an item in a refresh context, replace its forecasts in a second context through the store, remove the item in the first and save; delete a Feature; run NoPendingModelChangesTest and the KPI 13 after-run on the restored dev database
```

```text
Feature names no forecast type, meaning no forecast row type and not ItemForecast, and WhenForecast and StartForecast hold no Feature or Team navigation (lists empty, compared both ways); the two loads issue no SELECT on the forecast tables while the port read does; the refresh save raises no DbUpdateConcurrencyException and the item's forecast and histogram rows are gone; deleting a Feature removes its forecast and histogram rows; no pending model change or one empty expand-only migration; the second ratchet list is [ItemForecastStore]; KPI 13 after-numbers recorded
```

```text
A remaining navigation or forecast type named by Feature (a forecast row type or ItemForecast) is reported with its offender; an include left in a repository shows a forecast SELECT on the two loads or a refresh conflict; a cascade lost shows orphan rows
```

##### Promises

P1

P2

P3

#### Prefactoring

None.

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

LighthouseAppContext

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:270

Extend

```text
The same mapping block keeps the FK, column and delete behaviour; it re-maps navigation-less.
```

StartForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/StartForecast\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

WhenForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/WhenForecast\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

PortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

LeafCapacityInForecastingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveriesControllerArchiveTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveriesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliverySufficiencyDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryUnknownForecastDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeliveryWithLikelihoodDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureDtoStartForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Slice00OneForecastPerBatchScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastWhileItUpdatesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Slice02StopEndsAForecastScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice02StopEndsAForecastScenarios\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Slice05CancelAllScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice05CancelAllScenarios\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

SkipUnchangedForecastsAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Slice02ConfirmedNowScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/Slice02ConfirmedNowScenarios\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

UpdateControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UpdateControllerTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastRowsAreReadThroughTheForecastStoreArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs\:1

Extend

```text
The matcher and the made-up offenders are rewritten to the shapes that still reach the rows (a set of a row type asked from the context, the histogram navigation of a row named in an expression); the list stays the store alone
```

FeatureListParityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastOnTheLaneIdentityOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

LighterRoundsOnPostgresTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

PortfolioMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

RepositoryConditionLookupOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

TeamMetricsReadsParityOnBothProvidersTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureUnknownForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureWhenWorkBeginsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureForecastWindowBeyondTheHorizonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowBeyondTheHorizonTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureForecastWindowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

InstanceDayAnchorEntityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastUpdaterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastBeyondTheHorizonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastBeyondTheHorizonTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastInputFingerprintTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastServiceStartDayTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

MultiTeamJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DependencyRefreshReporterTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DependencyVerdictIdentityTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DatabaseMaintenanceGateTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/DatabaseMaintenanceGateTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

CancelAllWhileWorkIsAdmittedTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/CancelAllWhileWorkIsAdmittedTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

UpdateQueueServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/UpdateQueueServiceTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

RoundWriteBackDuringDatabaseMaintenanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RoundWriteBackDuringDatabaseMaintenanceTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

OrphanedFeatureCleanupServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/OrphanedFeatureCleanupServiceTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

DeletionTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureGraphReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

FeatureListReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastConfirmationRepositoryRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

ForecastGatherReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

PortfolioCatalogueReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Extend

```text
Existing owner of this code; edited in place as the slice requires
```

Forecasting

ARCHITECTURE\.md\:1

Extend

```text
Existing architecture document; section 4 updated.
```

Forecasting

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Extend

```text
Existing context map ADR; glossary term added.
```

Slice04StopARefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04StopARefreshSpecifications\.cs\:1

Extend

```text
Existing test; arrange edit only
```

Story6055ActivityNamesTheWorkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Story6055ActivityNamesTheWorkScenarios\.cs\:1

Extend

```text
Existing test; arrange edit only
```

Story6055ActivityNamesTheWorkTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Story6055ActivityNamesTheWorkSpecifications\.cs\:1

Extend

```text
Existing test; arrange edit only
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Extend

```text
Existing test; arrange edit only
```

ForecastsArrangedForTheFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsArrangedForTheFeatures\.cs\:1

Extend

```text
The double the arranges go through, renamed by the S5 work (per-instance rows for in-memory arranges); the older name no longer exists
```

DeliveryJointForecastIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs\:1

Extend

```text
Existing support or test edited in place: Arrange only: seeds forecasts through the store or the port instead of Feature's forecast members; assertions unchanged
```

DeliveryForecastPublishingServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Extend

```text
Existing support or test edited in place: Arrange only: seeds forecasts through the store or the port instead of Feature's forecast members; assertions unchanged
```

IFeatureRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Extend

```text
Existing interface edited in place: Remove the including reads and their interface members with the forecast includes
```

IPortfolioRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs\:1

Extend

```text
Existing interface edited in place: Remove the including reads and their interface members with the forecast includes
```

IDeliveryRepository

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs\:1

Extend

```text
Existing interface edited in place: Remove the including reads and their interface members with the forecast includes
```

ApiHelpers

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:1

Extend

```text
S5 keeps the original-named GetPortfolioByIdAnExecuteAction overloads and moves their callers back to them; it deletes only the WithoutForecasts overloads this feature added
```

ApiHelpersTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/ApiHelpersTest\.cs\:1

Extend

```text
Existing owner edited in place: Tests of the deleted overloads go with them
```

DeliveriesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Extend

```text
S5 moves this caller from the forecast-less or including delivery read to the one remaining read of its shape (Archive and the free-tier count in the controller; GetRecordableByPortfolio in the updater), so no route reads forecast rows twice
```

PortfolioUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Extend

```text
S5 moves this caller from the forecast-less or including delivery read to the one remaining read of its shape (Archive and the free-tier count in the controller; GetRecordableByPortfolio in the updater), so no route reads forecast rows twice
```

OneRefreshPerUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

UnitNumbersRecorder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryJointRollupDtoTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ArchivedDeliveryReadStabilityIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ArchivedDeliveryWriteRefusalIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

BlackoutForecastShiftDeliveryIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftDeliveryIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryArchiveClosurePinIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryFeatureSelectionScopeIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

SharedClockBaselineFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

FastWithManyFeaturesAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

MultiTeamJointForecastDeliveryIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/MultiTeamJointForecastDeliveryIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

QuietWriteBackAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

RecurringBlackoutRulesDeliveryIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

RecurringBlackoutRulesWriteBackIntegrationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DependencySingleDecisionArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryJointForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

FeatureMissingForecastRowTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

AggregatedBeyondTheHorizonTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

AggregatedWhenForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedWhenForecastTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryCompletionForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ItemForecastReaderRelationalTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ItemForecastStoreMaterialisationTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ForecastServiceCrossTeamDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ForecastServiceDependencyTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ForecastWorkerBoundTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastWorkerBoundTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

BlackoutForecastShiftWriteBackTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

WriteBackTriggerServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ForecastRunThatCannotEndTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ItemForecastTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryMetricValuesProjectorTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DeliveryMetricSnapshotRecordingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

DefaultFeatureSizingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

ItemForecast

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Extend

```text
S5 removes the navigations of the forecast rows: this reader of the Team of a row changes to read the TeamId the row already holds
```

PortfolioMetricsController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

FeaturesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

PortfolioMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

TeamMetricsService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

ForecastUpdater

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

ForecastService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

InProgressFeatureResolution

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/InProgressFeatureResolution\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

FeatureListService

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

IFeatureListReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

IUnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

UnitReader

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

DeliveryRulesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

DeliverySourcesController

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

DeliveryForecastPublishingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

DeliveryMetricSnapshotRecordingHandler

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:1

Extend

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

FeatureDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

FeatureListRowDto

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

WriteBackTriggerService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

DependencyFacts

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

DependencyDecision

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyDecision\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

IDependencyDecision

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyDecision\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

FeatureDependencyRendering

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/FeatureDependencyRendering\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

DependencyRefreshReporter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs\:1

Extend

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

CycleTimeOutliersFollowTheProcessBehaviourChartTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

CycleTimeOutliersWithoutProcessLimitsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

DeliveriesControllerUtcTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

DeliveryRulesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

DeliverySourcesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

FeaturesControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

PortfolioMetricsControllerTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

TeamMetricsServiceTests

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

DeliveryForecastPublishingHandlerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

FeatureListServiceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

InProgressFeatureResolutionTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/InProgressFeatureResolutionTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

FeatureRepositoryDoubles

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

FeatureDependencyRenderingTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/FeatureDependencyRenderingTest\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

WorkItemServiceTestBuilder

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Extend

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

IDependencyRefreshReporter

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyRefreshReporter\.cs\:1

Extend

```text
D16: the reporter reads forecasts from the async port, so ReportOn returns Task and WorkItemService awaits it; behaviour unchanged
```

WorkItemService

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Extend

```text
D16: the reporter reads forecasts from the async port, so ReportOn returns Task and WorkItemService awaits it; behaviour unchanged
```

ForecastLogicLivesInForecastingArchUnitTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs\:1

Extend

```text
Feature leaves the list of types that build the aggregated forecast; list edit only
```

KernelCatalogue

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Extend

```text
The measured blockers of the rows that lost their navigations changed; the catalogue entries follow the measurement
```

Slice05LighterRoundsScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice05LighterRoundsScenarios\.cs\:1

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Slice01WalkingSkeletonScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice01WalkingSkeletonScenarios\.cs\:1

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Slice01ForecastRoundsRunOnTheirOwnThreadsScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice01ForecastRoundsRunOnTheirOwnThreadsScenarios\.cs\:1

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Slice03FeaturesListReadsScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice03FeaturesListReadsScenarios\.cs\:1

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

Slice04OneListPerOwnerScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice04OneListPerOwnerScenarios\.cs\:1

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

MovedRoutesLoadForecastRowsOnceScenarios

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:1

Extend

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

UnitReadsItsSubsetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

UpgradeFixture

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

RefreshesStayTheSameTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

TeamMetricsFollowTheTeamRefreshTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Extend

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

FeatureHasNoChildWorkItemsYetTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

FeatureListControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

FeatureListRowsTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

ForecastedStartDateAcceptanceTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

TeamMetricsControllerTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

DeliveryFeatureSizeTest

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

ForecastsKeptOnTheFeatures

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsKeptOnTheFeatures\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

ForecastsOfTheFeaturesItIsShown

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsOfTheFeaturesItIsShown\.cs\:1

Extend

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

##### Impact

EF mapping and model snapshot

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/LighthouseAppContext\.cs\:270

Changed

```text
Navigation-less HasOne<T>().WithMany().HasForeignKey with the same column and delete behaviour.
```

repositories

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/FeatureRepository\.cs\:84

Changed

```text
Four include chains removed.
```

repositories

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/PortfolioRepository\.cs\:137

Changed

```text
Include removed; Portfolio load reads no forecast rows.
```

repositories

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/Repositories\/DeliveryRepository\.cs\:149

Changed

```text
Include removed; Delivery readers already ask the port.
```

migrations and manifest

Lighthouse\.Backend\/Lighthouse\.Backend\/Data\/Migrations\:1

UnchangedCompatible

```text
Expected none; if NoPendingModelChangesTest reports a change, one empty expand-only migration through Create-Migration.ps1.
```

docs

ARCHITECTURE\.md\:1

Changed

```text
Section 4 and ADR-270 glossary updated in the same slice.
```

slice target

docs\/product\/architecture\/adr\-270\-bounded\-contexts\-context\-map\-and\-module\-layout\.md\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Feature\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/StartForecast\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/WhenForecast\.cs\:1

Changed

```text
Edited by this slice as declared; behaviour unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/LeafCapacityInForecastingTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerArchiveTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliverySufficiencyDtoTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryUnknownForecastDtoTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryWithLikelihoodDtoTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoStartForecastTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureDtoTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/Slice00OneForecastPerBatchScenarios\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/ForecastWhileItUpdatesAcceptanceTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice02StopEndsAForecastScenarios\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ResponsiveDuringUpdates\/Slice05CancelAllScenarios\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/SkipUnchangedForecastsAcceptanceTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/SkipUnchangedForecasts\/Slice02ConfirmedNowScenarios\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Slice04StopARefreshSpecifications\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Story6055ActivityNamesTheWorkScenarios\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/TaskManager\/Story6055ActivityNamesTheWorkSpecifications\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/UpdateControllerTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs\:1

Changed

```text
The matcher and the made-up offenders are rewritten to the shapes that still reach the rows (a set of a row type asked from the context, the histogram navigation of a row named in an expression); the list stays the store alone
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/FeatureListParityOnPostgresTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/ForecastOnTheLaneIdentityOnPostgresTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LighterRoundsOnPostgresTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/PortfolioMetricsReadsParityOnBothProvidersTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TeamMetricsReadsParityOnBothProvidersTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureUnknownForecastTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowBeyondTheHorizonTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/FeatureForecastWindowTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/InstanceDayAnchorEntityTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdaterTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastBeyondTheHorizonTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastInputFingerprintTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceStartDayTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/MultiTeamJointForecastTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.BeyondTheHorizon\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyRefreshReporterTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DependencyVerdictIdentityTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/DatabaseMaintenanceGateTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/CancelAllWhileWorkIsAdmittedTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/UpdateQueue\/UpdateQueueServiceTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/BackgroundServices\/Update\/RoundWriteBackDuringDatabaseMaintenanceTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/OrphanedFeatureCleanupServiceTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/DeletionTests\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureGraphReaderRelationalTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/FeatureListReaderRelationalTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastConfirmationRepositoryRelationalTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/ForecastGatherReaderRelationalTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

slice target

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs\:1

Migrated

```text
Test follows its code: arrange or location edit only, assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsArrangedForTheFeatures\.cs\:1

Changed

```text
The double the arranges go through, renamed by the S5 work (per-instance rows for in-memory arranges); the older name no longer exists
```

test support

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryJointForecastIntegrationTest\.cs\:1

Migrated

```text
Arrange only: seeds forecasts through the store or the port instead of Feature's forecast members; assertions unchanged
```

test support

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryForecastPublishingServiceTest\.cs\:1

Migrated

```text
Arrange only: seeds forecasts through the store or the port instead of Feature's forecast members; assertions unchanged
```

repository interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureRepository\.cs\:1

Changed

```text
Remove the including reads and their interface members with the forecast includes
```

repository interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IPortfolioRepository\.cs\:1

Changed

```text
Remove the including reads and their interface members with the forecast includes
```

repository interface

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IDeliveryRepository\.cs\:1

Changed

```text
Remove the including reads and their interface members with the forecast includes
```

API helper

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/APIHelpers\.cs\:1

Changed

```text
S5 keeps the original-named GetPortfolioByIdAnExecuteAction overloads and moves their callers back to them; it deletes only the WithoutForecasts overloads this feature added
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Helpers\/ApiHelpersTest\.cs\:1

Changed

```text
Tests of the deleted overloads go with them
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveriesController\.cs\:1

Changed

```text
S5 moves this caller from the forecast-less or including delivery read to the one remaining read of its shape (Archive and the free-tier count in the controller; GetRecordableByPortfolio in the updater), so no route reads forecast rows twice
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/BackgroundServices\/Update\/PortfolioUpdater\.cs\:1

Changed

```text
S5 moves this caller from the forecast-less or including delivery read to the one remaining read of its shape (Archive and the free-tier count in the controller; GetRecordableByPortfolio in the updater), so no route reads forecast rows twice
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/OneRefreshPerUnitTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitNumbersRecorder\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/DeliveryJointRollupDtoTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryReadStabilityIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ArchivedDeliveryWriteRefusalIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BlackoutForecastShiftDeliveryIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryArchiveClosurePinIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DeliveryFeatureSelectionScopeIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/DependencyAwareForecasting\/SharedClockBaselineFixture\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/FastWithManyFeaturesAcceptanceTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/MultiTeamJointForecastDeliveryIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/QuietWriteBack\/QuietWriteBackAcceptanceTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesDeliveryIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/RecurringBlackoutRulesWriteBackIntegrationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DependencySingleDecisionArchUnitTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryJointForecastTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureMissingForecastRowTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedBeyondTheHorizonTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/AggregatedWhenForecastTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/Forecast\/DeliveryCompletionForecastTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastStoreMaterialisationTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceCrossTeamDependencyTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastServiceDependencyTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastWorkerBoundTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/BlackoutForecastShiftWriteBackTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerServiceTest\.StartDates\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ForecastRunThatCannotEndTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/DeliveryMetricValuesProjectorTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandlerTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultFeatureSizingTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids (rows seeded by item id, Team and Feature set through TeamId and FeatureId); assertions and expected values unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Models\/Forecast\/ItemForecast\.cs\:1

Changed

```text
S5 removes the navigations of the forecast rows: this reader of the Team of a row changes to read the TeamId the row already holds
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/PortfolioMetricsController\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/FeaturesController\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/PortfolioMetricsService\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/FlowMetrics\/Application\/TeamMetricsService\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Adapters\/Background\/ForecastUpdater\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/ForecastService\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/InProgressFeatureResolution\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Implementation\/FeatureListService\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Services\/Interfaces\/Repositories\/IFeatureListReader\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Contracts\/IUnitReader\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReader\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliveryRulesController\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DeliverySourcesController\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandler\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Promises\/Application\/Policies\/DeliveryMetricSnapshotRecordingHandler\.cs\:1

Changed

```text
S5 deletes the WithoutForecasts siblings this feature added and moves every caller back to the original-named read
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureDto\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DTO\/FeatureListRowDto\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Forecasting\/Application\/WriteBack\/WriteBackTriggerService\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Domain\/Dependencies\/DependencyFacts\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyDecision\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyDecision\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/FeatureDependencyRendering\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/DependencyRefreshReporter\.cs\:1

Changed

```text
S5 takes the forecast-dependent parts off Feature: the dependency path and the start of a Feature ask the forecast port or ItemForecast instead of Feature members
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersFollowTheProcessBehaviourChartTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/CycleTimeOutliers\/CycleTimeOutliersWithoutProcessLimitsTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveriesControllerUtcTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliveryRulesControllerTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DeliverySourcesControllerTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeaturesControllerTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/PortfolioMetricsControllerTests\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/FlowMetrics\/Application\/TeamMetricsServiceTests\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Promises\/Application\/Policies\/DeliveryForecastPublishingHandlerTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/FeatureListServiceTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/InProgressFeatureResolutionTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/FeatureRepositoryDoubles\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/FeatureDependencyRenderingTest\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/WorkItemServiceTestBuilder\.cs\:1

Changed

```text
S5 keeps the reads of the original names: set-up and mocks follow the callers back to them, and the dependency path asks the forecast port; assertions and expected values unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/Dependencies\/IDependencyRefreshReporter\.cs\:1

Changed

```text
D16: the reporter reads forecasts from the async port, so ReportOn returns Task and WorkItemService awaits it; behaviour unchanged
```

production

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/WorkItems\/Application\/WorkItemService\.cs\:1

Changed

```text
D16: the reporter reads forecasts from the async port, so ReportOn returns Task and WorkItemService awaits it; behaviour unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs\:1

Changed

```text
Feature leaves the list of types that build the aggregated forecast; list edit only
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/KernelCatalogue\.cs\:1

Changed

```text
The measured blockers of the rows that lost their navigations changed; the catalogue entries follow the measurement
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice05LighterRoundsScenarios\.cs\:1

Changed

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice01WalkingSkeletonScenarios\.cs\:1

Changed

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice01ForecastRoundsRunOnTheirOwnThreadsScenarios\.cs\:1

Changed

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice03FeaturesListReadsScenarios\.cs\:1

Changed

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/Slice04OneListPerOwnerScenarios\.cs\:1

Changed

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs\:1

Changed

```text
S5 removes the forecast navigations: the list edit or set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitReadsItsSubsetTest\.cs\:1

Changed

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UpgradeFixture\.cs\:1

Changed

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/RefreshesStayTheSameTest\.cs\:1

Changed

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/WorkItems\/TeamMetricsFollowTheTeamRefreshTest\.cs\:1

Changed

```text
Refresh fixtures that build services by hand register the forecast reader the dependency report asks (D16)
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DTO\/FeatureHasNoChildWorkItemsYetTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListControllerTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/FeatureListRowsTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ForecastedStartDates\/ForecastedStartDateAcceptanceTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/TeamMetricsControllerTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/DeliveryFeatureSizeTest\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsKeptOnTheFeatures\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestDoubles\/ForecastsOfTheFeaturesItIsShown\.cs\:1

Changed

```text
S5 removes the forecast navigations: set-up moves to the store or to ids; assertions and expected values unchanged
```

##### Agreement

None.

##### Not applicable

prefactoring

```text
S5 removes members and navigations from files that each hold one type (Feature.cs, WhenForecast.cs, StartForecast.cs, LighthouseAppContext.cs, the three repositories); nothing moves or splits. The arrange edits are test-only.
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
Feature names no forecast type; forecast rows hold no navigation to Feature or Team; lists empty, compared both ways; second ratchet list shrinks to [ItemForecastStore]
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ItemsHoldNoForecastArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ItemsHoldNoForecastArchUnitTest"
```

###### T6

```text
Readers ratchet list is empty once the includes of Feature's forecast navigations are removed; both directions
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter "FullyQualifiedName~ReadersAskForTheForecastOfAnItemArchUnitTest"
```

##### Contract tests

None.

## ADRs

- 013 The forecast of an item is a Forecasting aggregate — Proposed
