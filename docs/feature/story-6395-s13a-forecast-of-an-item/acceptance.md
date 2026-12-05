# Acceptance brief: story\-6395\-s13a\-forecast\-of\-an\-item

## Slices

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
