# Product brief: story\-6395\-s13a\-forecast\-of\-an\-item

## Request

```text
Story #6395 S13 feature A: the forecast of an item becomes its own Forecasting aggregate, ItemForecast, read and written through Forecasting's ports; Feature loses its forecast navigations and members, per the DESIGN record docs/feature/story-6395-s13-aggregate-boundaries-in-persistence/feature-delta.md (nwdes feature A, rows A1-A5).
```

## Work

L

```text
Loading a Feature on the refresh path no longer drags its forecast rows in, and the forecast round owns its rows alone, so refresh and forecast round stop sharing a conflict surface and the seam for referring to items by id exists.
```

### Rework

None.

## Promises

### P1

Outcome

```text
The forecast rows of an item (its completion rows, start rows and their simulation histograms) belong to one Forecasting aggregate, ItemForecast, and are read and written only through Forecasting's reader and store ports; Feature names no forecast type and the forecast rows hold no navigation to the Feature or the Team.
```

#### Amendment

None.

### P2

Outcome

```text
Every reader gets the same answers as before: the same forecast rows per reader shape, the same likelihoods, dates and API responses; the forecast round saves in the same transaction and raises PortfolioForecastsUpdated then ForecastRoundFinished at the same point; foreign keys, cascades and snapshot values are unchanged.
```

#### Amendment

None.

### P3

Outcome

```text
Loading a Feature on the refresh path and loading a Portfolio read no forecast rows; only a reader that asks the forecast reader port loads them.
```

#### Amendment

None.

## Scope

```text
ItemForecast and its unit tests, IItemForecastReader, IItemForecastStore and ItemForecastStore, ConfirmForecastsAsOf moving to the store, the Feature forecast members and navigations, the three forecast DTOs, FeatureForecastWindow, the 7 controllers, the Promises, Work Items and write-back readers, the forecast round's write, the EF mapping of the forecast rows, the test arrange edits, the four new architecture ratchets, and ADR and ARCHITECTURE.md updates, as listed in the DESIGN record
```

```text
FeatureWork.Team, Feature.Teams and Portfolio.Features (S13 feature B, story-6395-s13b-units-by-id-in-loads)
```

```text
Moving the forecast row entity files into Modules/Forecasting, and any schema, route, response, copy or UI change
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
ItemForecast holds the forecast logic of an item; Feature's forecast members become one-line delegates to it, and only ItemForecast builds AggregatedWhenForecast
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S2

```text
The forecast reader and store ports and the ItemForecastStore adapter exist beside the navigation, and for each ForecastParts choice the port returns exactly the rows the old include returned
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S3

```text
The API readers (three forecast DTOs, FeatureForecastWindow and the seven controllers) ask the forecast reader port, batched once per request, with unchanged responses
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S4

```text
The Promises, Work Items and write-back readers ask the port, the forecast round writes through the store in the same transaction with the same events, and ConfirmForecastsAsOf lives in the store
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S5

```text
Feature's forecast navigations, includes and delegates are gone, the forecast rows keep their foreign keys and cascades without navigations, a Feature load on the refresh path and a Portfolio load read no forecast rows, and the KPI 13 after-run is recorded
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
