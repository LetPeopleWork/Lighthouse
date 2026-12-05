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
