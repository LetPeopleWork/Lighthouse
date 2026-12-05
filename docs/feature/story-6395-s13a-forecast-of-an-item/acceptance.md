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

None.
