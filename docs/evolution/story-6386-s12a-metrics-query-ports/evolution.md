# Story 6386 S12a — Five query ports behind the two metrics controllers

Delivered 2026-12-15. ADO #6386, an improvement item of Epic 6264 (DD28 of Epic 6455). Workspace:
`docs/feature/story-6386-s12a-metrics-query-ports/`.

## What was delivered

Backend only, behaviour-free: no route, DTO, answer, guard or migration changed. `TeamMetricsController` and
`PortfolioMetricsController` keep their class names and hold HTTP concerns only; the logic moved into read-side
query ports, the ones the unit metrics controller will use.

- **S6. `IChartBlackoutDays`** marks the blackout days of a chart window in one place (two copies gone).
- **S7. `IThroughputViewQuery`** chooses the throughput, process behaviour and predictability reads for a view.
- **S8. `IOverTimeHistory`** checks the window, horizon and kind, then reads the series.
- **S9. `IBlockedHistoryQuery`** reads blocked items and the blocked count history, with one reading rule.
- **S10. `IFeatureForecastContext`** (Forecasting) gathers the Features with their forecasts and blackout days.

The convention is ADR-298; `ARCHITECTURE.md` section on the read path names the five ports.

## What was learnt

- The oracles bind the ports by type name through reflection. A missing member fails loudly, so it stayed; typed calls
  are an open advisory.
- The blackout seam rule now names two readers instead of a population of controllers; deriving the population is open
  (owner design).
- Declaring supports after an oracle approval makes nwdes refuse the candidate close (`OracleChanged`): declare
  supports before the approval, or expect one re-approval per slice.
- EXAMINE sees only test names and the compare probes. All 19 rows were recorded as observation gaps and waived by the
  host in the maintainer's name, each with coverage cited. `metrics-answers-compare` was identical on 366 responses
  and 3 snapshot tables (a first run differed in one sampled refinement figure, which did not repeat).

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because no user-visible text or behaviour changed; the architecture text is in `ARCHITECTURE.md` and ADR-298 (done in S10's docs commit). |
| Screenshots | N/A, because nothing a user sees changed (and screenshots are deferred to the end of Epic 6455). |
| Demo data | N/A, because no stored shape or data changed. |
| Website assets | N/A, because no `docs/assets/` file changed. |
| Clients (CLI, MCP) | N/A, because no route, DTO, status or text changed. |
| Context map, `ARCHITECTURE.md` | Done: `ARCHITECTURE.md` read path names the five ports. ADR-270 needs nothing: the ports sit inside Flow metrics and Forecasting, and no context, term, edge or event was added. |
| Usage-data event | N/A, because the item adds no user action to count. |
| Mutation | Done: S6 100 %, S7 90.91 %, S8 96.30 %, S9 93.55 %, S10 100 % (`mutation/results.md`); frontend N/A. |
| Release notes | N/A; written at /release. |
| Maintainer decisions | DL21 followed: #6386 ran AFK, standard rigor, #6378 out, no ADO items for R1 to R3. Host decisions 1 to 6 followed: (1) the throughput port's parameter is `leafUnit`, typed as the concrete `Team` because the code has no leaf-unit type (design ruling, confirmed by the host); (2) controller class names kept; (3) ADR-298 file name; (4) S6 re-measured and diffed the blackout copies; (5) standard rigor models; (6) no property-based package. No departure. |
| Gates | Full gates as of S10 (`dotnet build` 0 warnings, 0 errors; filtered `dotnet test` 19196 passed, 0 failed); nothing but records and docs after it. The frontend is untouched. |

## Open, non-blocking

- Design: derive the blackout seam rule's reader population (RecurringBlackoutEventsSeamArchUnitTest).
- Oracle: acceptance E6 wording (only the within-SLE route refuses a bad horizon); the S9 generator window is 24 days,
  not 30; the stale call-site counts in the acceptance text; typed calls instead of reflection.
