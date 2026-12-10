# Acceptance brief: story\-6395\-s13b\-units\-by\-id\-in\-loads

## Slices

### S1

##### Covers

P1

```text
Run the IL rule over the compiled backend
```

```text
No type outside the closed set of navigation declarers reads, sets, loads or maps the Team of Feature work, the Teams of a Feature or the Teams of a Portfolio; the reader list is empty and compared both ways; a made-up offender per member, per setter, per lambda and per query load is named; the exempt declarers are not
```

```text
The maintainer sees one rule name every remaining user of the unit navigations, then pass once readers use the leaf unit id and ask the unit port for names
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FeatureWorkHoldsTheLeafUnitIdArchUnitTest\.cs

NothingReadsTheUnitsOfAFeatureItsWorkOrAPortfolio\_SoTheListOfReadersIsEmpty

```text
A reader that only moves from the getter to a query include or a mapped handle, or a reader hidden in a lambda or async method, would pass; the scan counts handles and walks compiler-made types
```

###### Obligations


##### Covers

P3

```text
Existing API, DTO, reader, snapshot and event tests and the EF model check run unmodified after the readers move
```

```text
They stay green; no table, column, key or join table changes
```

```text
Nothing a user sees or the database stores changes
```

##### Disposition

NotTested

```text
Carried by the existing unmodified API, DTO and reader tests and NoPendingModelChangesTest; this oracle adds no second observation of it
```

crafter

### S2

##### Covers

P1

```text
Build the database model of the application for SQLite and for PostgreSQL without connecting, and look at a Feature's work and the Feature
```

```text
A Feature's work has no navigation to its Team, the Team none back to the work, and neither the work nor the Feature has a member that holds a Team or a list of Teams
```

```text
Loading a Feature can no longer load the Team on the other side of the Work Items and Organisation boundary; a failure names each remaining member, such as FeatureWork.Team and Feature.Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.FeatureWorkHoldsOnlyTheTeamIdAndNoWayToLoadTheTeam

```text
A Team reached through an inherited base-class member of the work or Feature, or through another entity type the work navigates to; the IL rule on the navigations-into-another-context list covers that wider net
```

###### Obligations


##### Covers

P3

P1

```text
Build the database model for SQLite and for PostgreSQL without connecting, and read the foreign key from a Feature's work to its Team
```

```text
The foreign key is still there on column TeamId, required, pointing at the Team's id, deleting with the Team, and named FK_FeatureWork_Teams_TeamId, in table FeatureWork
```

```text
Deleting a Team still deletes the work rows assigned to it, and the stored schema does not change when the navigation goes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.FeatureWorkStillPointsAtItsTeamByTodaysForeignKey

```text
A second, extra foreign key, or a changed type or nullability of the TeamId column itself; the pending-model-changes check on both providers catches those
```

###### Obligations



##### Covers

P3

```text
Build the database model for SQLite and for PostgreSQL without connecting, and read the indexes of a Feature's work
```

```text
A unique index on FeatureId then TeamId exists and is named IX_FeatureWork_FeatureId_TeamId
```

```text
A Feature still holds at most one work row per Team after the navigation goes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.AFeatureHoldsAtMostOneWorkRowPerTeam

```text
Losing the separate index on TeamId alone; the pending-model-changes check on both providers catches that
```

###### Obligations



##### Covers

P3

```text
Compare the database model in code with the latest migration snapshot of SQLite and of PostgreSQL after the navigation is removed
```

```text
No pending model change on either provider, with the check left unmodified
```

```text
Removing the navigation changes no table, column, foreign key, cascade or index the database stores
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

NoPendingModelChangesTest

```text
A schema change recorded together with a new migration and snapshot; the expand-only migration guard and the slice review catch a new migration
```

###### Obligations


### S3

##### Covers

P2

```text
Run the IL rule over the compiled backend and list every production type that reads, sets, loads or maps a Portfolio's Features
```

```text
Only the Portfolio and the model that maps its Features use them; the list of users is empty, so a Work Item service reading the Portfolio's Features or a repository including them is named and fails the rule
```

```text
The maintainer sees no code outside the Portfolio and the model reading the Portfolio's Features, so readers ask Work Items for them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

NothingOutsideThePortfolioReadsItsFeatures\_SoTheListOfReadersIsEmpty

```text
A reader that reaches the Features only inside a lambda, an async method or an Include expression
```

###### Obligations


##### Covers

P2

```text
Feed the rule made-up types that read, set, include or lambda-read a Portfolio-like member Features, plus one that reads another member and one Delivery-like type with its own Features
```

```text
Each made-up reader of the Portfolio-like Features is named with the member, lambdas are named with the writing type, the other-member and Delivery-like types are not named
```

```text
The maintainer reads a failure that names each remaining reader and nothing else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpReaderOrSetterOfThePortfolioFeatures\_FailsAndIsNamedWithTheMember

```text
A rule that names only direct getter calls but misses lambdas or loaded members, or that names any type with a Features member
```

###### Obligations



##### Covers

P3

```text
Compare the reader list in both directions and apply the fixed exemption of the Portfolio and the model
```

```text
A listed reader that no longer reads fails and is named for deletion; an exempt type may use the member without being named while a non-exempt one is named; the list stays empty so nothing is loosened
```

```text
No architecture rule or list is loosened, and the list shrinks only by deletion
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AListedReaderThatNoLongerReads\_FailsAndIsNamedUntilItIsDeleted

```text
A one-way comparison that ignores stale list entries, or an exemption that also hides non-exempt readers
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up reader of a Portfolio-like Features member written inside a lambda
```

```text
The reader is named with the type that wrote the lambda, not the compiler-made nested type
```

```text
The maintainer reads the real owner of a lambda reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpReaderInsideALambda\_IsNamedWithTheTypeThatWroteTheLambda

```text
A rule that skips compiler-made lambda types or names them by their nested name
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up async method that reads a Portfolio-like Features member
```

```text
The reader is named with the type that wrote the async method, not its state machine
```

```text
The maintainer reads the real owner of an async reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpAsyncReader\_IsNamedWithTheTypeThatWroteTheAsyncMethod

```text
A rule that skips async state machines or names them by their nested name
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up query that loads a Portfolio-like Features member through an expression
```

```text
The query's type is named with the member
```

```text
The maintainer sees a loading Include of the Features named as a reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpQueryThatLoadsThePortfolioFeatures\_FailsAndIsNamed

```text
A rule that follows only direct calls and ignores member handles in expressions
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up reader of another Portfolio-like member and a Delivery-like type with its own Features
```

```text
Neither is named
```

```text
The maintainer is not told about code that does not read the Portfolio's Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpTypeThatOnlyHoldsFeaturesOfItsOwn\_IsNotNamed

```text
A rule that names any type with a member called Features
```

###### Obligations



##### Covers

P2

```text
Feed the rule a made-up declarer of the Portfolio-like Features once exempt and once not
```

```text
It is named when not exempt and not named when exempt
```

```text
The Portfolio and the model may keep using the member while everyone else is named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

AMadeUpDeclarerOfThePortfolioFeatures\_IsNotNamedWhileItIsExemptAndIsNamedWhenItIsNot

```text
An exemption that hides non-exempt readers, or no exemption at all
```

###### Obligations



##### Covers

P2

```text
A Team refresh gives default size to one Feature, and another refresh gives it to six Features
```

```text
Both refreshes read the Portfolio's Features the same number of times and read all Teams the same number of times
```

```text
A refresh of a Portfolio with many default-sized Features loads no more than one with a single such Feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

A\_refresh\_reads\_the\_Features\_and\_the\_Teams\_as\_often\_for\_many\_default\_sized\_Features\_as\_for\_one

```text
The reads are hoisted out of the per-Feature loop but each still happens twice per refresh, or the count is compared against a fixed literal that hides growth beyond it
```

###### Obligations


##### Covers

P3

```text
A refresh sizes a default Feature of 5 items for two Teams stored Atlantic then Pacific, where the work of the Portfolio's other Feature shows up first for Pacific and then Atlantic
```

```text
Pacific gets 3 items and Atlantic 2: the leftover item goes to the Team whose work shows up first
```

```text
The leftover item of a default-sized Feature lands on the same Team as before the change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

A\_leftover\_item\_of\_a\_default\_sized\_Feature\_goes\_to\_the\_Team\_whose\_work\_shows\_up\_first\_in\_the\_Portfolio

```text
Teams are taken in stored order, or sorted by name or id, instead of first-appearance order
```

###### Obligations


##### Covers

P3

```text
A refresh sizes a Feature owned by Pacific and then a Feature with no owner, default size 5, Teams stored Atlantic then Pacific
```

```text
The Feature without owner gives all 5 items to Pacific and none to Atlantic, because Pacific gained work earlier in the same pass
```

```text
Default work given earlier in a refresh still counts for the next Feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/DefaultSizedWorkReadsThePortfolioOnceTest\.cs

A\_Team\_that\_got\_default\_work\_earlier\_in\_the\_pass\_shares\_in\_the\_next\_default\_sized\_Feature

```text
The involved Teams are read once before the Features are sized, so work given during the pass is ignored
```

###### Obligations


##### Covers

P2

```text
A forecast round runs over a Portfolio with changed inputs, one Feature and two Teams that both have work
```

```text
The round asks for all Teams once, and the Feature still gets a forecast for each of the two Teams
```

```text
A forecast round no longer re-reads every Team with its connection, options and field definitions two more times, and its forecasts are the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs

PortfolioRound\_WithChangedInputsOverTwoTeams\_AsksForAllTeamsOnceAndForecastsEachTeamsWork

```text
A round that asks for all Teams in the planning step, again when it gathers the throughput and again when it simulates, which asks three times; or a round that asks once but loses a Team and forecasts only one of them
```

###### Obligations


##### Covers

P2

```text
A manual forecast is asked for one Team and a number of remaining items
```

```text
All Teams are never asked for, and the forecast still holds its full number of trials
```

```text
A manual forecast for a Team opens no read of every Team of the instance, and its answer is the same
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundReadsTheTeamsOnceTest\.cs

ManualForecast\_ForOneTeam\_NeverAsksForAllTeamsAndStillRunsItsTrials

```text
A manual forecast that reads all Teams once or twice to find the Team it was already handed, or one that never reads them but runs no trials
```

###### Obligations


### S4

##### Covers

P2

```text
Build the stored-data model of both database providers without a connection and look at what a Portfolio can load
```

```text
A Portfolio has no navigation backed by a member, no many-to-many list backed by a member and no declared member of any kind leading to Features on either provider; the shadow inverse EF adds to the Feature's list of Portfolios is not counted, since no Portfolio member holds Features through it
```

```text
Loading a Portfolio no longer loads the Feature graph; a Portfolio's Features are asked of Work Items
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/PortfolioFeaturesJoinWithoutANavigationTest\.cs

PortfolioFeaturesJoinWithoutANavigationTest\.APortfolioHasNoWayToLoadTheFeaturesItHolds

```text
Would still pass for a Feature member declared on Portfolio's base class (none today), and for a string-named include through the shadow inverse; the readers ratchet covers production readers. NoPendingModelChangesTest cannot see a navigation at all. RED before the removal (commit 400534479, worktree run): failed on both providers naming Portfolio.Features; GREEN after it (daf546b96): 4 of 4 passed.
```

###### Obligations


##### Covers

P3

```text
Build the stored-data model of both database providers without a connection and look at the list of Portfolios a Feature holds
```

```text
A Feature still lists the Portfolios holding it through table FeaturePortfolio, column FeaturesId pointing at Feature and column PortfoliosId pointing at Portfolio, each deleted with its row
```

```text
Every Feature keeps the Portfolios it belongs to, stored exactly as before, and deleting a Feature or a Portfolio still removes its links
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/PortfolioFeaturesJoinWithoutANavigationTest\.cs

PortfolioFeaturesJoinWithoutANavigationTest\.AFeatureStillListsThePortfoliosHoldingItThroughTodaysJoinColumns

```text
Would still pass if the key order or the PortfoliosId index changed (JoinTablesArePinnedTest and NoPendingModelChangesTest hold those). It adds over NoPendingModelChangesTest that it compares with today's columns, not with the migrations, so a new migration that renames PortfoliosId or drops a cascade cannot turn it green, and over JoinTablesArePinnedTest that it reads both providers and ties the remaining Feature-side list to those columns. Deliberate breaks seen red: PortfoliosId renamed to PortfolioId, and Restrict on FeaturesId, each on both providers, then restored.
```

###### Obligations




##### Covers

P3

```text
Compare the stored-data model of each provider with the migrations after the navigation is removed
```

```text
No pending model change on SQLite or on PostgreSQL, with the test file unmodified
```

```text
The database schema does not change: no table, column, foreign key, cascade or join column
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/NoPendingModelChangesTest\.cs

NoPendingModelChangesTest

```text
Would still pass if a migration were added alongside a rename; the row above pins today's columns independently of the migrations.
```

###### Obligations



##### Covers

P4

```text
Run the navigations-into-another-context rule over the compiled model after the removal
```

```text
Its inline list no longer holds Portfolio.Features, and the list equals the navigations found, both ways
```

```text
The maintainer sees Portfolio.Features leave the navigations-into-another-context list
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/NoNavigationIntoAnotherContextsEntityArchUnitTest\.cs

NoNavigationIntoAnotherContextsEntityArchUnitTest

```text
Would still pass only if both the list entry and the navigation stayed, which the first row refuses; the both-ways comparison names a listed navigation that no longer exists.
```

###### Obligations




##### Covers

P4

```text
Run the ratchet over the production readers of a Portfolio's Features
```

```text
No production type reads Portfolio.Features; the list stays empty, compared both ways
```

```text
Readers ask Work Items for a Portfolio's Features; no reader comes back
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest\.cs

PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest

```text
Would still pass for a reader through reflection or a string-named EF include; the first row removes the member those would need.
```

###### Obligations




##### Covers

P2

```text
Read the Features of a Portfolio through Work Items for a Portfolio with none, a Feature held by two Portfolios, and a Portfolio with many Features
```

```text
Exactly the Features linked in the join table, read once per route
```

```text
Pages and forecasts show the same Features of a Portfolio as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/Repositories\/PortfolioCatalogueReaderRelationalTest\.cs

PortfolioCatalogueReaderRelationalTest and the FastWithManyFeatures classes

```text
Existing unchanged readers; they would still pass if a craft-edited arrange stopped storing its Features and a case then read an empty set where its assertion tolerates one. Reviewers check that the arrange edits store Features explicitly (the design's measured cause of empty reads).
```

###### Obligations




##### Covers

P4

```text
Run the earlier slices' checks of the Feature's work after this removal
```

```text
Feature work still has no Team navigation and keeps its TeamId foreign key; no production reader of FeatureWork.Team or Feature.Teams returns; unit names resolve as before
```

```text
The earlier removals stay done while Portfolio.Features goes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Data\/FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest\.cs

FeatureWorkMapsTheLeafUnitIdWithoutANavigationTest and FeatureWorkHoldsTheLeafUnitIdArchUnitTest

```text
Preserved obligations of the earlier slices in unchanged files; they add no new observation here and would pass for any change that leaves Feature work alone.
```

###### Obligations






### S5

##### Covers

P5

```text
The maintainer reads the KPI 13 measurements document after the last slice is done
```

```text
The after-run for the unit side and the Portfolio load, taken on a fresh copy of the baseline, is recorded, and the catalogue entries for the two navigations are marked closed
```

```text
The maintainer sees the measured payoff for units and the closed catalogue entries
```

##### Disposition

NotTested

```text
A measurement document, no code: no public port or declared locator observes it. It is checked by the whole-candidate review and EXAMINE. A grep would only see that a row exists, not that the number was measured the baseline way.
```

whole\-candidate\-review\-and\-examine

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Loading a Feature's work shows only the id of its leaf unit; the unit's name still appears wherever a user sees it, taken through the unit reader, and the Team no longer arrives with the Feature.
```

```text
The oracle sees structure and load shape; it does not show that every screen, DTO and event still names the right unit, including for a Feature whose unit was renamed or removed.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A Portfolio no longer carries its Features: asking for a Portfolio's Features goes to Work Items and returns the same Features, and the rules over them (for example membership and limits) still hold; loading a Portfolio does not load the Feature graph.
```

```text
The oracle does not show every reader of a Portfolio's Features, nor that rules such as add, remove and cascade behave the same for an empty, large or archived Portfolio.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A user sees no change and the stored data is unchanged: API responses, DTOs, snapshots, events and the database schema (tables, columns, keys, cascades) stay the same, and no existing test or architecture rule was loosened.
```

```text
Green tests do not show unchanged output on real data; edited or deleted tests could hide a change, and the oracle does not compare response bodies before and after.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
The architecture rules for B list no user, and the cross-context navigation list no longer contains Feature.Teams, FeatureWork.Team or Portfolio.Features, with the lists compared in both directions.
```

```text
A list can shrink while the navigation survives under another name, and a rule cannot prove that nothing else reaches the removed edges.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
The after-run for the unit side and the Portfolio load is on record in the KPI 13 measurements using the baseline's method, and the catalogue entries for these two navigations are closed.
```

```text
A recorded number does not show it was measured the same way as the baseline or that load really dropped; closed entries do not show the navigation is gone.
```

None.

None.

None.

### Waivers

#### E4

```text
The maintainer, through the standing permission of 2026-12-05 for observation-gap waivers in this run; recorded by the host
```

```text
2026-12-10T08:29:02Z
```

```text
The examiner saw both rules pass with empty reader lists, but no public probe prints the contents of the cross-context navigation list.
```

```text
The two-way list test passes in architecture-rules. The host read the list in NavigationsIntoAnotherContext.cs: eight entries, none of Feature.Teams, FeatureWork.Team or Portfolio.Features.
```

#### E5

```text
The maintainer, through the standing permission of 2026-12-05 for observation-gap waivers in this run; recorded by the host
```

```text
2026-12-10T08:29:02Z
```

```text
The KPI 13 measurements and the catalogue are internal documents; the public examine workspace does not hold them.
```

```text
The whole-candidate review read the After-run B5 section and the ADR-291 rows and found them consistent with the code.
```

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe architecture-rules (no fragment): Test Run Successful, 2894 total, 2894 passed. Probe ef-model-unchanged: 'No changes have been made to the model since the last migration' for both Sqlite and Postgres. Probe backend-tests ran in same batch and was cut by the 120s-class limit (exit 124), no result.
```

```text
Answer comparisons origin/main (806c9add0) vs HEAD (9e8a4b188), all VERDICT IDENTICAL: deliveries 23 answers; forecast 128; refresh 343 (incl. 2136 parent-placement); access 10; platform 12; refresh-reactions: Team refresh recorded identically (Team Voyager 22 in progress, 5 blocked on both). Zero differences in Feature list, features, work-items, forecasts, metrics. Note: base origin/main is much older than S13B alone, so this covers the sum of changes.
```

```text
architecture-rules FeatureWorkHoldsTheLeafUnitId: 7/7 pass incl. NothingReadsTheUnitsOfAFeatureItsWorkOrAPortfolio_SoTheListOfReadersIsEmpty, made-up reader/query/lambda offenders named, listed-but-no-longer-reading fails (both-way). NoNavigationIntoAnotherContext: 10/10 pass incl. EveryNavigationIntoAnotherContextsEntity_IsOnTheBaseline_AndEveryListedNavigationStillExists (both-way) and unlisted/stale-list failure tests. The list contents themselves and a Portfolio.Features reader rule by name were not visible to me; a name filter for Portfolio rule not probed. KPI 13 measurements doc and catalogue are not in the public workspace (public dir empty), so S5 not observable.
```

### E2

met

#### Observations

```text
Answer comparisons origin/main (806c9add0) vs HEAD (9e8a4b188), all VERDICT IDENTICAL: deliveries 23 answers; forecast 128; refresh 343 (incl. 2136 parent-placement); access 10; platform 12; refresh-reactions: Team refresh recorded identically (Team Voyager 22 in progress, 5 blocked on both). Zero differences in Feature list, features, work-items, forecasts, metrics. Note: base origin/main is much older than S13B alone, so this covers the sum of changes.
```

```text
architecture-rules FeatureWorkHoldsTheLeafUnitId: 7/7 pass incl. NothingReadsTheUnitsOfAFeatureItsWorkOrAPortfolio_SoTheListOfReadersIsEmpty, made-up reader/query/lambda offenders named, listed-but-no-longer-reading fails (both-way). NoNavigationIntoAnotherContext: 10/10 pass incl. EveryNavigationIntoAnotherContextsEntity_IsOnTheBaseline_AndEveryListedNavigationStillExists (both-way) and unlisted/stale-list failure tests. The list contents themselves and a Portfolio.Features reader rule by name were not visible to me; a name filter for Portfolio rule not probed. KPI 13 measurements doc and catalogue are not in the public workspace (public dir empty), so S5 not observable.
```

### E3

met

#### Observations

```text
Probe architecture-rules (no fragment): Test Run Successful, 2894 total, 2894 passed. Probe ef-model-unchanged: 'No changes have been made to the model since the last migration' for both Sqlite and Postgres. Probe backend-tests ran in same batch and was cut by the 120s-class limit (exit 124), no result.
```

```text
Answer comparisons origin/main (806c9add0) vs HEAD (9e8a4b188), all VERDICT IDENTICAL: deliveries 23 answers; forecast 128; refresh 343 (incl. 2136 parent-placement); access 10; platform 12; refresh-reactions: Team refresh recorded identically (Team Voyager 22 in progress, 5 blocked on both). Zero differences in Feature list, features, work-items, forecasts, metrics. Note: base origin/main is much older than S13B alone, so this covers the sum of changes.
```

### E4

unmet

#### Observations

```text
architecture-rules PortfolioFeatures: 17/17 pass incl. NothingOutsideThePortfolioReadsItsFeatures_SoTheListOfReadersIsEmpty, made-up reader/query/lambda/async offenders named, exempt declarer checked one way, stale listed reader fails. Together with earlier leaf-unit rule (7/7, empty list) the first two rules list no user. NOT seen: the contents of the navigations-into-another-context list, so the claim that Feature.Teams, FeatureWork.Team and Portfolio.Features are absent from it is only implied by the both-way test passing, not shown.
```

observation_gap

#### Waiver

```text
The maintainer, through the standing permission of 2026-12-05 for observation-gap waivers in this run; recorded by the host
```

```text
2026-12-10T08:29:02Z
```

```text
The examiner saw both rules pass with empty reader lists, but no public probe prints the contents of the cross-context navigation list.
```

```text
The two-way list test passes in architecture-rules. The host read the list in NavigationsIntoAnotherContext.cs: eight entries, none of Feature.Teams, FeatureWork.Team or Portfolio.Features.
```

### E5

unmet

#### Observations

```text
Looked for the KPI 13 measurements document (after-run rows, baseline method, catalogue closure) via examine read of the public workspace (empty) and the declared probes (none prints it). Could not see it.
```

observation_gap

#### Waiver

```text
The maintainer, through the standing permission of 2026-12-05 for observation-gap waivers in this run; recorded by the host
```

```text
2026-12-10T08:29:02Z
```

```text
The KPI 13 measurements and the catalogue are internal documents; the public examine workspace does not hold them.
```

```text
The whole-candidate review read the After-run B5 section and the ADR-291 rows and found them consistent with the code.
```
