# ADR-298: A read\-side query port composes the answer a route serves and a controller holds only HTTP concerns
Status: Accepted

## Context

```text
TeamMetricsController and PortfolioMetricsController hold blackout annotation, view choice, window checks, blocked history and Feature gathering twice; the C1 unit metrics controller must answer for every level through one controller (DD28).
```

## Decision

```text
A read-side query port per capability composes computed metrics, snapshot series, history reads and calendar facts into what one route serves, takes a unit when the answer depends on one, and lives in the module that owns the answer. I*MetricsService keeps computing and caching metrics. A controller keeps routing, guard, parameter checks, 404 and response mapping. An architecture rule lists what the two metrics controllers may no longer depend on, grown per slice. ADR-059 names the two controllers as the places that fetch blackout days; since this decision the chart marking is done by `IChartBlackoutDays` and the Feature forecast windows by `IFeatureForecastContext`, so neither controller depends on the blackout calendar any more. `IChartBlackoutDays` is calendar-only (a date range, no unit). The other ports are `IThroughputViewQuery` (leaf unit), `IOverTimeHistory`, `IBlockedHistoryQuery` and `IFeatureForecastContext`.
```

## Alternatives

```text
One facade over all metrics (rejected: five reasons to change); handler framework (rejected: no second caller kind); shared controller base (rejected: forces one shape on two keyspaces); ports taking Team or Portfolio (rejected: C1 serves every level).
```

## Consequences

```text
One read layer; ARCHITECTURE.md section 6 amended; the metrics controllers shrink as a by-product; later controllers (S12b) follow the same rule; a new port needs a home module decided by who owns the answer.
```
