# Story 6395 S13 A — the forecast of an item is its own aggregate

Delivered 2026-12-06. ADO #6395 (S13, aggregate boundaries in persistence), feature A: the item side.
Workspace: `docs/feature/story-6395-s13a-forecast-of-an-item/`. Feature B (`Portfolio.Features`, the unit side)
follows later.

## What was delivered

Backend only. The forecast of an item is now its own aggregate.

- `ItemForecast` (in `Lighthouse.Backend/Models/Forecast/`) holds one item's when-forecasts and start-forecasts and
  the rules about them (for example, whether the item can be forecast). It refers to the item by id.
- Forecasting publishes the ports `IItemForecastReader` and `IItemForecastStore`, and `ForecastParts`, in
  `Modules/Forecasting/Contracts`. `ItemForecastStore` is the adapter, in `Modules/Forecasting/Adapters/Persistence`.
- `Feature` and `Delivery` hold no forecast navigation any more. The `WhenForecast` and `StartForecast` rows refer to
  the item and the Team by id only. The foreign keys and the cascades are unchanged. There is no migration.
- Every reader (controllers, Promises, Metrics, the dependency path) asks the reader port. The forecast round writes
  through the store, in one save at the same point as before. The events `PortfolioForecastsUpdated` and
  `ForecastRoundFinished` fire where they fired before.
- Three IL architecture rules guard the result: `ItemsHoldNoForecastArchUnitTest`,
  `ForecastRowsAreReadThroughTheForecastStoreArchUnitTest` and `ForecastLogicLivesInForecastingArchUnitTest`. The
  Forecasting inbound rule now exempts the types Forecasting publishes in `Contracts`.
- KPI 13: no item load or unit load carries a forecast row any more. The refresh path loads 8,043 fewer rows on the
  dev data (`docs/feature/story-6395-s13-aggregate-boundaries-in-persistence/design/kpi13-measurements.md`).

Decisions D1 to D20 are in `docs/feature/story-6395-s13a-forecast-of-an-item/architecture.md`.

## Key commits

- `1a273068a` Delivery, Promises and the delivery routes ask the forecast port.
- `e18c685c9` `Feature` and its forecast rows lose their navigations; the reads lose their forecast includes.
- `6432078d1` the forecast of an item decides the start, the Feature what it observed.
- `d45afbc7e` fix: the dependency path asks Forecasting whether a blocker can be forecast.
- `354a804fb` the oracle: items hold no forecast, and forecast rows are not loaded unless asked.
- `0f1d212b4` the forecast of an item asks itself whether it can be forecast.
- `b7e8a45c5` KPI 13 after-run for S13 A5.
- `bcaf5de50` mutation results.
- `b429c94b6` whole-candidate review accepted; `fc9a482f7` EXAMINE accepted, E5 met.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A: no user-facing page under `docs/` describes where a forecast is stored; behaviour a user sees did not change. |
| Screenshots | N/A: no UI change. |
| Demo data | N/A: no new data shape; the rows keep their shape. |
| Website assets | N/A: no asset changed. |
| Clients (CLI, MCP) | N/A: no route or DTO shape changed. `git diff 43de20191..HEAD --stat -- Lighthouse.Backend/Lighthouse.Backend/API` lists 16 files. They are controllers, a constructor that now takes the forecast, and DTO classes split into their own files. The public properties of `FeatureDto`, `DeliveryWithLikelihoodDto`, `FeatureLikelihoodDto` and the `FeatureList*` DTOs are the same before and after. |
| Context map, `ARCHITECTURE.md` | Done, with this commit: ADR-270 (glossary row "Forecast of an item", the data-ownership row for Forecasting, the Forecasting context row), the ADR-291 catalogue rows, and `ARCHITECTURE.md` §4. The unit side stays marked as target until feature B. |
| Usage-data event | N/A, as DEVOPS answered in `docs/feature/story-6395-s13-aggregate-boundaries-in-persistence/feature-delta.md`: "N/A, because S13 is behaviour-free; nothing a user does changes, so no event can show use." |
| Mutation | Done: 92.7 % on the changed lines (38 killed of 41; 100 % without the equivalent mutants). See `docs/feature/story-6395-s13a-forecast-of-an-item/mutation/results.md`, section A-final. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- Two low findings of the candidate review, both for feature B: `ForecastParts.CompletionAndStartsWithoutHistograms`
  has no user yet, and the Portfolio members `AllWithoutForecasts` and `OneWithoutForecasts` keep names from before
  the move.
- The S1 oracle has a length-count gate; its note stays as it is.
- The Stryker config `stryker-config.delivery-joint-likelihood-slice02.json` filters on the name of a class that no
  longer exists. It is stale and should be removed or fixed.
- The KPI target of 20 % lower warm median is met only by the Portfolio metrics; other routes did not reach it.
  Feature B (B5 owes its after-run) is where the unit side is measured.
