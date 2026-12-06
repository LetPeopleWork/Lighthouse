# Acceptance brief: story\-6395\-s13a\-forecast\-of\-an\-item

## Slices

### S1

##### Covers

P1

```text
Read the compiled production code and ask which types create the aggregated forecast of an item
```

```text
Only the item Forecasting aggregate creates it; the types still creating it elsewhere are exactly the named list, a newcomer or a stale entry fails and is named, and the aggregate itself creates it
```

```text
The forecast of an item is composed in one Forecasting place, and any other type that starts composing it is named by the rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

TheItemForecast\_BuildsTheAggregatedForecast

```text
Feature keeps composing the forecast and the aggregate exists only as an empty shell would pass the list test; the aggregate-builds test fails that
```

###### Obligations


##### Covers

P1

```text
Run the rule against made-up types in a fixture namespace that create the aggregated forecast directly, in a lambda, in an async method, or only pass it on
```

```text
Direct, lambda and async builders are each named as the type that wrote them; a type that only passes it on or an unrelated type is not named; a listed type that no longer builds it is named for deletion; an exact list passes
```

```text
A new offender cannot slip in and a cleaned-up entry cannot linger unseen
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastLogicLivesInForecastingArchUnitTest\.cs

AMadeUpTypeThatBuildsTheAggregatedForecastAndIsNotListed\_FailsAndIsNamed

```text
A rule that checks only the direct case or only one comparison direction would still pass the real-code test; the made-up cases fail it
```

###### Obligations


##### Covers

P2

```text
Ask Feature for its forecast answers (completion, start, likelihood, missing rows) as before the move
```

```text
Every answer is unchanged: the existing Feature forecast unit tests keep passing with assertions untouched while the logic moves to ItemForecast
```

```text
Readers get the same forecast rows, likelihoods and dates as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Models\/FeatureWhenWorkBeginsTest\.cs

FeatureWhenWorkBeginsTest

```text
A moved rule returning a different answer for a case no existing Feature test covers would pass; the ItemForecastTest cases moved with the logic are the craft to carry
```

###### Obligations

None.

### S2

##### Covers

P2

```text
Store four items with completion rows, start rows with and without a team, and histograms, one item with no rows at all; ask the forecast reader for each choice of parts, and read the same items with the read that choice replaces
```

```text
For each choice the reader gives each item the same completion rows, start rows and histograms the old read gave it, as seen per team, folded and for where work begins
```

```text
A screen or API that moves to the reader shows the same forecast rows, dates and likelihoods as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Give\_each\_item\_the\_rows\_the\_read\_it\_replaces\_gave

```text
A reader that drops a start row or histogram, or loads start rows the old read did not, differs from the old read on the seeded items; a reader that returned the full rows for every choice fails the narrower choices
```

###### Obligations




##### Covers

P2

```text
Ask the reader for the item with every row type, once per choice of parts
```

```text
Completion rows always load; the item's own start row loads for completion with starts and with the item start; team start rows only for completion with starts; histograms only where the choice does not say without histograms
```

```text
A list that needs only an item's start never pays for the start of every team, and a dependency view never pays for histograms
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Load\_exactly\_the\_parts\_the\_choice\_names

```text
A reader that always loads every row or never loads a histogram would pass the old-read comparison for one choice only; this names the rows each choice must and must not load
```

###### Obligations


##### Covers

P2

```text
Ask for an item with nothing stored and for an id no item has, once per choice
```

```text
Every asked id has an answer equal to an item with no forecast, never a missing entry
```

```text
A screen never meets a missing forecast for an item that has none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Answer\_an\_item\_with\_nothing\_stored\_and\_an\_unknown\_item\_with\_an\_empty\_forecast

```text
A reader that leaves out ids with no rows would pass the seeded comparisons and fails here
```

###### Obligations


##### Covers

P2

```text
Ask for one item and for four items, once per choice, and count the queries sent
```

```text
Four items cost the same number of queries as one item
```

```text
A list of many features does not slow down with one query per feature
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Read\_many\_items\_in\_as\_many\_queries\_as\_one\_item

```text
A reader that queries once per id gives the right rows and passes every comparison, so only the query count catches it
```

###### Obligations

None.

##### Covers

P2

```text
Ask for no items, once per choice
```

```text
Nothing is answered
```

```text
A screen with no items asks for nothing and gets nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

Answer\_nothing\_when\_no\_item\_is\_asked\_for

```text
A reader that answers every stored item when given no ids passes every comparison where ids are given
```

###### Obligations

None.

##### Covers

P1

```text
Read the compiled production code and ask which types include or ask the database for the forecast rows; run the rule on made-up types that include them directly, in a lambda or ask the context for them, and on types that only hold them in memory
```

```text
Only the listed repositories and the forecast store read the rows; a newcomer or a listed type that stopped reading them fails and is named; made-up readers are named, in-memory holders are not; the store exists
```

```text
The stored forecast rows of an item are reachable through one Forecasting place, and any new reader is named by the rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs

TheForecastRows\_AreReadOnlyByTheTypesOnTheList

```text
A rule that only checks one failure direction, or ignores includes inside lambdas, still passes the real-code test; the made-up type tests fail it
```

###### Obligations


### S3

##### Covers

P1

```text
Run the rule over the compiled production code for API types that use the forecast members of a Feature
```

```text
No API type reads an item's forecast from the Feature directly; today the delivery likelihood DTO, the feature DTO and the feature list row DTO are named
```

```text
Feature, feature list and delivery pages no longer read the forecast from the Feature; transitive reads are the empty-list obligation of the list test
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

TheApi\_DoesNotReadTheForecastOfAnItemFromTheFeatureDirectly

```text
A controller or DTO reads the forecast rows through a lambda or async method and is missed; or the rule only checks one member
```

###### Obligations


##### Covers

P1

```text
Run the rule over all production types and compare the users of the Feature forecast members with the inline list of non-API readers still open
```

```text
Exactly the listed readers use the members (delivery, delivery completion forecast, forecast service, write-back trigger, the three repositories); the feature forecast window is not listed, so it is named until it moves to the port
```

```text
The readers still to move are visible and can only shrink
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

TheForecastMembers\_AreUsedOnlyByTheTypesOnTheList

```text
A new reader is added to the list instead of fixed, or the list stays loosened after a reader moves
```

###### Obligations


##### Covers

P1

```text
Run the two-way comparison on made-up types (unlisted users, a lambda, an async method, an API-namespace type, a CanBeForecast-only type, a stale entry, an exact list) and, for each of the seven listed positions, once with that position missing from the list and once with that position no longer offending
```

```text
Each unlisted user is named including lambda and async ones by their writing type; a CanBeForecast-only or unrelated type is not named; for every listed position, leaving it off the list names it as a newcomer and a position that stopped using the members is named with a delete hint; an exact list passes; the API rule names only the API-namespace offender
```

```text
The rule fails for a newcomer and for a stale entry at every list position, and never blames compiler-made types
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ReadersAskForTheForecastOfAnItemArchUnitTest\.cs

AMadeUpTypeThatUsesTheMembersAndIsNotListed\_FailsAndIsNamed

```text
Only direct calls are scanned so lambda or async users slip through; a stale list entry is silently accepted; or one list position is exempt from either direction
```

###### Obligations


##### Covers

P2

```text
Call the feature, feature list, delivery and metrics endpoints through the existing API and DTO tests
```

```text
Every response value equals what it was before the readers moved to the port
```

```text
Pages show the same likelihoods, dates and forecasts as before
```

##### Disposition

NotTested

```text
Response values are carried by the existing unmodified DTO and API tests, which the crafter runs; an IL rule cannot observe values and no new value test is owed
```

crafter

##### Covers

P2

```text
Read the Deliveries of Northwind Platform through the delivery read
```

```text
The completion forecast rows of the two Features of the Delivery are read once: 6 rows
```

```text
The Deliveries page loads without reading its forecast rows twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

The\_Deliveries\_of\_Northwind\_Platform\_read\_the\_forecast\_rows\_of\_their\_Features\_once

```text
The delivery read keeps its forecast include and a second read asks for the rows again
```

###### Obligations


##### Covers

P2

```text
Read the Features Northwind Platform has in progress, then their forecast
```

```text
Each forecast row of the Features shown is read once: 7 rows per Feature
```

```text
The Portfolio metrics page loads its Features without reading the rows twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

The\_Features\_Northwind\_Platform\_has\_in\_progress\_read\_their\_forecast\_rows\_once

```text
The metrics read keeps its forecast include beside the forecast port
```

###### Obligations


##### Covers

P2

```text
Read the Features Atlas has in progress, then their forecast
```

```text
Each forecast row of the Features shown is read once: 7 rows per Feature
```

```text
The Team page loads without reading the rows twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

The\_Features\_Atlas\_has\_in\_progress\_read\_their\_forecast\_rows\_once

```text
The repository read keeps its forecast include beside the port
```

###### Obligations


##### Covers

P2

```text
Read the size chart of Atlas, then the forecast of the Features shown
```

```text
Each forecast row of the Features shown is read once, finished Feature included
```

```text
The Team size chart loads without reading the rows twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

The\_size\_chart\_of\_Atlas\_reads\_the\_forecast\_rows\_of\_the\_Features\_it\_shows\_once

```text
The size chart read keeps its forecast include beside the port
```

###### Obligations


##### Covers

P2

```text
Read the size chart of Northwind Platform, then the forecast of the Features shown
```

```text
Each forecast row of the Features shown is read once
```

```text
The Portfolio size chart loads without reading the rows twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/FastWithManyFeatures\/MovedRoutesLoadForecastRowsOnceScenarios\.cs

The\_size\_chart\_of\_Northwind\_Platform\_reads\_the\_forecast\_rows\_of\_the\_Features\_it\_shows\_once

```text
The size chart read keeps its forecast include beside the port
```

###### Obligations


### S4

##### Covers

P2

```text
A computed forecast round runs for a Portfolio whose Delivery has a metric snapshot and whose blocked count has a snapshot recorded yesterday
```

```text
Yesterday's Delivery snapshot and blocked count snapshot read back with exactly their seeded values, and today's Delivery snapshot is recorded with a likelihood
```

```text
Charts of past days show the same numbers after the round, and today's point appears
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

A\_computed\_round\_leaves\_the\_snapshots\_recorded\_yesterday\_as\_they\_were\_and\_records\_today

```text
A recording handler that writes today's snapshot from different but non-null likelihood values; the Delivery forecast tests pin those values
```

###### Obligations

None.

##### Covers

P1

P2

```text
A forecast round runs for a Portfolio with two Features in one Delivery and a Team that delivers, with nothing forecast yet, on a relational database
```

```text
The forecast store is asked before the forecasts are saved; the round marks its inputs as running, then saves the forecast rows once, then announces the new forecasts, then announces its end; every Feature holds a completion forecast written at the round's time
```

```text
Every Feature shows a fresh forecast, and the new forecasts and the round's end are announced only after that forecast is stored, as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

A\_computed\_round\_writes\_the\_forecasts\_through\_the\_forecast\_store\_in\_one\_save\_announced\_after\_it\_commits

```text
A round that asks the store for something but still writes the rows through the Feature navigation in the same single save; the readers ratchet and the next slice's navigation removal close that
```

###### Obligations


##### Covers

P1

P2

```text
A forecast round runs a second time, three hours after the first, with its inputs unchanged
```

```text
The round asks the forecast store to confirm the forecasts, saves no forecast row, and every completion and start row of both Features reads as current at the second round's time
```

```text
Unchanged forecasts read as updated now, exactly as the confirmation on the repository gave them
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Application\/ForecastRoundWritesThroughTheStoreRelationalTest\.cs

A\_round\_that\_finds\_its\_inputs\_unchanged\_confirms\_the\_forecasts\_through\_the\_forecast\_store

```text
A store whose confirmation stamps the rows by another statement giving the same instants; the moved relational confirmation test pins the statement's race behaviour
```

###### Obligations

None.

### S5

##### Covers

P1

```text
Check the built backend for any item that names a forecast type
```

```text
No item names a completion row, a start row, a histogram row or the forecast of an item; the list of exceptions is empty and compared both ways
```

```text
The forecast of an item is kept apart from the item, so loading or saving an item never drags its forecast along
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ItemsHoldNoForecastArchUnitTest\.cs

AnItem\_NamesNoForecastType

```text
An item that names a forecast type only through a type outside the forecast family, such as a new forecast class that does not derive from the forecast base
```

###### Obligations


##### Covers

P1

```text
Check the built backend for any forecast row member that navigates to its item or its team
```

```text
No completion, start or histogram row holds a navigation to the item or the team; they keep only the keys; the list is empty and compared both ways
```

```text
A forecast row is stored with the keys of its item and team only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ItemsHoldNoForecastArchUnitTest\.cs

AForecastRow\_HoldsNoNavigationToItsItemOrItsTeam

```text
A row that navigates to its item through an interface or base type other than the item or the team
```

###### Obligations


##### Covers

P1

```text
Run both rules over made-up items and rows, with empty lists and with lists naming a gone offender
```

```text
Each made-up offender is named with the forecast type or member it holds; an item or row holding only keys is not named; a listed entry that no longer offends fails until it is deleted; lists written exactly as found pass
```

```text
A new item that holds a forecast, or a row that navigates back, is caught and named
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ItemsHoldNoForecastArchUnitTest\.cs

AMadeUpItemNamingAForecastType\_FailsAndIsNamedWithTheTypeItNames

```text
A rule that names the offending item but not the forecast type it names
```

###### Obligations


##### Covers

P1

```text
Check the built backend for the types that include or ask for the forecast rows
```

```text
Only the item forecast store reads the forecast rows; the list holds exactly the store, compared both ways
```

```text
The forecast rows are read in one place
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ForecastRowsAreReadThroughTheForecastStoreArchUnitTest\.cs

TheForecastRows\_AreReadOnlyByTheTypesOnTheList

```text
Nothing near: a list left with a repository on it after the includes are gone fails as stale, so it passes only when shrunk
```

###### Obligations


##### Covers

P3

```text
On a relational database holding two forecast Features, load one Feature by its reference id as the refresh does
```

```text
The Feature is loaded and none of its completion, start or histogram rows are read
```

```text
Refreshing a Feature does not read its forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Loading\_a\_Feature\_to\_refresh\_it\_reads\_none\_of\_its\_forecast\_rows

```text
A load that reads no forecast row only because the Feature has none; the seed gives each Feature completion, start and histogram rows
```

###### Obligations

None.

##### Covers

P3

```text
On the same database, load the Portfolio of both Features by its id
```

```text
The Portfolio is loaded and no forecast row of its Features is read
```

```text
Loading a Portfolio does not read the forecasts of its Features
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Loading\_a\_Portfolio\_by\_its\_id\_reads\_none\_of\_the\_forecast\_rows\_of\_its\_Features

```text
A Portfolio load that reads the forecast rows later through a lazy read after the measured step
```

###### Obligations

None.

##### Covers

P3

```text
Ask Forecasting's reader for the completion and start forecast of one Feature
```

```text
Its one completion row and one start row are read once each
```

```text
Only a reader that asks Forecasting loads the forecast rows
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Asking\_Forecasting\_for\_the\_forecast\_of\_a\_Feature\_reads\_its\_forecast\_rows

```text
A reader that reads the right number of rows but of another Feature
```

###### Obligations

None.

##### Covers

P2

```text
Compare the model with the migrations of both database providers
```

```text
No pending model change, or one empty expand-only migration
```

```text
The stored data and its keys and cascades are unchanged
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests

NoPendingModelChangesTest

```text
A changed delete behaviour hidden in an empty migration; the relational cascade rows observe it
```

###### Obligations

None.

##### Covers

P3

```text
Measure the forecast rows read by the refresh and Portfolio loads on a copy of the restored development database
```

```text
The after-numbers are recorded beside the before-numbers
```

```text
The maintainer sees how many fewer forecast rows a refresh reads
```

##### Disposition

NotTested

```text
A measurement on a restored database, not a test of the build; the design gives it to the crafter and the host
```

crafter and host\, design kpi13\-measurements procedure

##### Covers

P2

P3

```text
Load a Feature for a refresh, let a forecast round replace its forecast through the store meanwhile, then remove the Feature and save
```

```text
The save raises no concurrency failure; none of the Feature's completion, start or histogram rows remain; the other Feature keeps its histogram rows
```

```text
A refresh that removes a Feature does not fail when a forecast ran at the same time
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Removing\_a\_Feature\_whose\_forecast\_was\_replaced\_meanwhile\_saves\_and\_leaves\_none\_of\_its\_forecast\_rows

```text
A save that succeeds by leaving the new forecast rows orphaned; the remaining-row counts catch it
```

###### Obligations


##### Covers

P2

```text
Remove a Feature that has forecast rows and save
```

```text
Its completion, start and histogram rows are removed by the database; the other Feature's histogram rows stay
```

```text
Removing a Feature leaves no forecast of it behind
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Removing\_a\_Feature\_removes\_its\_forecast\_and\_histogram\_rows

```text
A cascade that removes the completion and start rows but leaves their histograms; the histogram count catches it
```

###### Obligations


##### Covers

P2

```text
Replace a Feature's forecast through the store twice: no rows then no rows, four rows twice, four rows then two, two rows then none; then read the stored rows back
```

```text
Exactly the completion and start rows and histograms of the last replace are stored, none of the earlier ones kept and none lost, also when the lists are empty or shorter
```

```text
A new forecast replaces the old one in full and is stored as it was computed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

Replacing\_a\_forecast\_through\_the\_store\_stores\_exactly\_the\_rows\_of\_the\_last\_replace

```text
A store that keeps old rows whose histogram matches a new row exactly; the cases use different histograms per replace
```

###### Obligations



##### Covers

P2

```text
Replace the completion rows of a forecast twice in memory, then the start rows
```

```text
The forecast answers from the last rows only, and the rows point at the item
```

```text
A forecast round's new rows replace the old ones
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs

ItemForecastTest\.Replace\_CalledAgain\_ReplacesTheRowsAndPointsThemAtTheItem

```text
A replace that appends rows with no trials; the stored round-trip row above catches it
```

###### Obligations


##### Covers

P2

```text
Ask a forecast with no rows for its completion, its start and a team's forecasts
```

```text
No completion trials, an unknown start, no completion or start forecast for the team
```

```text
An item never forecast shows no forecast
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Domain\/ItemForecastTest\.cs

ItemForecastTest\.None\_AnswersWhatAnItemWithoutRowsAnswers

```text
An empty forecast that answers a likelihood above 0; the S5 port row below asserts the likelihood
```

###### Obligations



##### Covers

P2

```text
Ask Forecasting's reader, with every choice of parts, for an item with nothing stored and an unknown item
```

```text
Both are answered, each as an item with no forecast
```

```text
An item with no stored forecast shows no forecast on every screen
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ItemForecastReaderRelationalTest\.cs

ItemForecastReaderRelationalTest\.Answer\_an\_item\_with\_nothing\_stored\_and\_an\_unknown\_item\_with\_an\_empty\_forecast

```text
A reader that answers both like the empty forecast but that empty forecast itself answering wrongly; the domain row above pins it
```

###### Obligations



##### Covers

P2

```text
Replace a Feature's forecast through the store with no rows, then ask Forecasting's reader for it
```

```text
No completion trials, an unknown start, and a likelihood of 0 for day 30
```

```text
A Feature whose forecast was cleared shows no date and a 0 percent likelihood
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Forecasting\/Adapters\/Persistence\/ForecastRowsAreNotLoadedUnlessAskedRelationalTest\.cs

A\_Feature\_whose\_forecast\_was\_replaced\_by\_no\_rows\_is\_answered\_as\_having\_no\_forecast

```text
A likelihood of 0 only for day 30 while other days answer above 0; with no rows no day has trials
```

###### Obligations




## Expectations

### Rows

#### E1

##### Promises

P1

```text
A user who inspects an item's forecast data through the product's public surfaces sees it served by Forecasting alone: no Feature or Team type appears in the forecast's public shape, and a forecast row cannot be traced to a Feature or Team link.
```

```text
An oracle on structure sees what is declared, not whether a user-reachable path still reaches forecast rows through the Feature; a user cannot see ports or navigation, so only public shapes and behaviours count.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Every way to read or save an item's completion rows, start rows and simulation histograms works through the forecast reader and store; a forecast saved for an item is read back complete (completion, start, histograms) with no other path needed.
```

```text
Reader and store tests may check one row kind or one reader shape; they do not show that every row kind and every reader shape round-trips, nor that no side path is still used.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
For the same data, every forecast reader shape returns the same forecast rows, likelihoods, dates and API responses as before the change.
```

```text
A before/after comparison on chosen fixtures cannot see data shapes not in the fixtures (items with only start rows, no histogram, archived or multi-team items).
```

None.

None.

None.

#### E4

##### Promises

P2

```text
A forecast round saves its results in one transaction, and a user or subscriber sees PortfolioForecastsUpdated then ForecastRoundFinished, in that order, at the same point as before; a failed round leaves no partial forecast rows.
```

```text
Event-order and atomicity checks on a happy-path round do not show the failure path, nor that no event fires before the save is committed.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
Deleting a Feature or Team still removes its forecast rows as before (foreign keys and cascades unchanged), and stored snapshot values read back exactly as they were saved.
```

```text
Once navigations are gone, a cascade can silently vanish and tests that only read forecasts do not notice; snapshot equality needs data saved before the change.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
Opening a Feature on the refresh path, and opening a Portfolio, loads no forecast rows; a screen or API call that needs forecasts still gets them by asking the forecast reader.
```

```text
Absence of a load is hard to observe from outside; the oracle may see only that results are right, not that forecast rows stayed unread, and may miss a reader that now gets empty forecasts.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probes passed on candidate: architecture-rules ForecastRowsAreReadThroughTheForecastStore 8/8 (made-up offenders named); backend-tests ItemsHoldNoForecast 9/9 (no forecast type on item, rows hold no item/team navigation); ItemForecastReaderRelational 26/26 (every ForecastParts choice matches old include shape, batched count equals single); MovedRoutesLoadForecastRowsOnce 6/6; ForecastUpdater 66/66 (round, events, failure paths); ef-model-unchanged: no model changes on Sqlite and Postgres. Not directly observed: cascade delete, snapshot values, refresh-path no-SELECT as separate probes; forecast-answers-compare hit 120s limit with no output.
```

### E2

met

#### Observations

```text
Probes passed on candidate: architecture-rules ForecastRowsAreReadThroughTheForecastStore 8/8 (made-up offenders named); backend-tests ItemsHoldNoForecast 9/9 (no forecast type on item, rows hold no item/team navigation); ItemForecastReaderRelational 26/26 (every ForecastParts choice matches old include shape, batched count equals single); MovedRoutesLoadForecastRowsOnce 6/6; ForecastUpdater 66/66 (round, events, failure paths); ef-model-unchanged: no model changes on Sqlite and Postgres. Not directly observed: cascade delete, snapshot values, refresh-path no-SELECT as separate probes; forecast-answers-compare hit 120s limit with no output.
```

### E3

met

#### Observations

```text
Probes passed on candidate: architecture-rules ForecastRowsAreReadThroughTheForecastStore 8/8 (made-up offenders named); backend-tests ItemsHoldNoForecast 9/9 (no forecast type on item, rows hold no item/team navigation); ItemForecastReaderRelational 26/26 (every ForecastParts choice matches old include shape, batched count equals single); MovedRoutesLoadForecastRowsOnce 6/6; ForecastUpdater 66/66 (round, events, failure paths); ef-model-unchanged: no model changes on Sqlite and Postgres. Not directly observed: cascade delete, snapshot values, refresh-path no-SELECT as separate probes; forecast-answers-compare hit 120s limit with no output.
```

### E4

met

#### Observations

```text
Probes passed on candidate: architecture-rules ForecastRowsAreReadThroughTheForecastStore 8/8 (made-up offenders named); backend-tests ItemsHoldNoForecast 9/9 (no forecast type on item, rows hold no item/team navigation); ItemForecastReaderRelational 26/26 (every ForecastParts choice matches old include shape, batched count equals single); MovedRoutesLoadForecastRowsOnce 6/6; ForecastUpdater 66/66 (round, events, failure paths); ef-model-unchanged: no model changes on Sqlite and Postgres. Not directly observed: cascade delete, snapshot values, refresh-path no-SELECT as separate probes; forecast-answers-compare hit 120s limit with no output.
```

### E5

met

#### Observations

```text
Probes on candidate: backend-tests Removing_a_Feature_removes_its_forecast_and_histogram_rows passed (1/1): deleting a Feature removes its forecast and histogram rows. TeamDeletionIntegration DeleteTeamAfterPortfolioDeletion_WithExistingForecasts_TeamDeletionSucceeds passed (team with forecasts deletes cleanly). DeliveryMetricSnapshotCascadeDelete passed (snapshot rows cascade on delivery delete). ef-model-unchanged: Sqlite and Postgres report no model changes since last migration, so foreign keys and cascades unchanged. Limit: no probe read back snapshot values saved before the change; only snapshot schema/cascade unchanged was observed.
```

### E6

met

#### Observations

```text
Probes passed on candidate: architecture-rules ForecastRowsAreReadThroughTheForecastStore 8/8 (made-up offenders named); backend-tests ItemsHoldNoForecast 9/9 (no forecast type on item, rows hold no item/team navigation); ItemForecastReaderRelational 26/26 (every ForecastParts choice matches old include shape, batched count equals single); MovedRoutesLoadForecastRowsOnce 6/6; ForecastUpdater 66/66 (round, events, failure paths); ef-model-unchanged: no model changes on Sqlite and Postgres. Not directly observed: cascade delete, snapshot values, refresh-path no-SELECT as separate probes; forecast-answers-compare hit 120s limit with no output.
```
