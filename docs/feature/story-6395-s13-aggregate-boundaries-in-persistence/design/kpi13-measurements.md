# KPI 13 measurements — S13 aggregate boundaries in persistence

## Before-run (2026-12-05, `main` at `681a105cf`)

### Set-up

- The dev database was restored with `Restore-DbBackup.ps1`, then the maintainer ran a full refresh. The instance ran with
  `lighthouse-app` (`dotnet run`, Debug build, SQLite, auth off, port 5169) and EF command logging turned on through
  `Serilog__MinimumLevel__Override__Microsoft.EntityFrameworkCore.Database.Command=Information`. The `Logging__LogLevel__…`
  variable in the measurement plan has no effect: the backend logs through Serilog.
- **The same data for the after-runs:** a copy of the database as measured is kept outside the repository, at
  `/storage/repos/Lighthouse-kpi13-baseline/LighthouseAppContext-2026-12-05.db` (taken with `sqlite3 .backup` before the
  first call). The after-runs in A5 and B5 start the instance on a copy of that file, because the live dev database
  changes with every refresh.
- Context: 120 Features, 3 Portfolios, 3 Teams, 177 `ForecastBase` rows, 3,642 `IndividualSimulationResult` rows,
  database file 1.5 MB. Measured unit: Portfolio 1 (104 Features) and Team 1 (102 `FeatureWork` rows), both on Azure
  DevOps. Machine: Ryzen 5 5600X; 1-minute load average 0.4 to 1.9 during the runs.
- Harness: `kpi13.py` (kept beside the baseline database). For each call it marks the log, makes the call, waits until
  the log is quiet, and collects every `Executed DbCommand` of the call.

### How the numbers are made

- **Rows loaded:** each logged SELECT is run again on the baseline copy, wrapped in `SELECT COUNT(*)`, with the call's
  known ids put back for its parameters (`@portfolioId`, `@teamId`, `@id` = 1). SQLite masks parameter values in the log
  (sensitive logging is on only for Postgres), so a SELECT with another parameter (setting keys, id lists, dates) is
  not counted; the "not replayed" column says how many. Forecast rows are the rows of SELECTs that read
  `ForecastBase` or `IndividualSimulationResult`.
- **Time:** HTTP wall time for the API calls, and the updater's own `duration=` for the refresh. EF logs each command
  in whole milliseconds, and almost every command here takes less than 1 ms, so the summed DB time (shown in the table)
  is a floor, not a measure. The after-run uses the same method, so the two can be compared.
- **Cold** is the first call of the session for that endpoint; the Feature list was called once before, as a trial.
  **Warm** is the 9 calls after it.

### Results

| Call | Route | SELECTs | Rows loaded | Forecast rows | Not replayed | Cold wall | Warm median / max | Summed DB ms (warm median) |
|---|---|---|---|---|---|---|---|---|
| Feature list (`ListRead`) | `GET /portfolios/1/feature-list` | 22 | 3,614 | 2,777 (5 SELECTs) | 5 | 108.7 ms | 35.9 / 53.7 ms | 1 |
| Portfolio load (`GetById`) | `GET /portfolios/1` | 7 | 516 | **0** | 1 | 91.4 ms | 8.8 / 9.7 ms | 0 |
| Portfolio list | `GET /portfolios` | 9 | 637 | **0** | 1 | 18.3 ms | 9.5 / 11.6 ms | 0 |
| Portfolio metrics | `GET /portfolios/1/metrics/wip` | 15 warm (24 cold) | 2,029 warm (3,176 cold) | 1,513 warm (2,394 cold) | 4 | 117.4 ms | 19.9 / 27.0 ms | 1 |
| Delivery list (`GetByPortfolioAsync`) | `GET /deliveries/portfolio/1` | 10 | 256 | 239 (2 SELECTs) | 1 | 10.5 ms | 6.2 / 6.9 ms | 0 |
| Team refresh, refresh path + its forecast round | `POST /teams/1` | about 4,100 commands | 24,544 | 8,043 (16 SELECTs) | 147 | 2,104 ms | 914 / 1,080 ms (`duration=`) | 6 |

In the refresh, the forecast round alone took 669 ms warm median (637 to 733). The delta refresh fetched 0 or few
items, so `FeatureWithReferenceId` ran no SELECT that loads forecasts. The forecast rows on that path come from the
forecast round's Portfolio load by id (`WHERE "p"."Id" = @id`, 73 runs in the log so far).

### Overlap: refresh and forecast round together, 10 runs

`POST /teams/1` and `POST /forecast/update/1` sent back to back, 10 times.

| Measure | Result |
|---|---|
| Runs where both finished | 10 of 10 |
| `Concurrency exception occurred` warnings | 0 |
| Errors | 0 |
| Write commands per run | 3,733 to 3,899 |
| Forecast round, Portfolio 1 | 658 ms in run 1 (`ForecastUpdater` `duration=`) |

### What this means for the agreed targets

1. **Portfolio load: 0 forecast rows already.** `GetById` and the Portfolio list do not include the forecasts today.
   The Portfolio-side forecast reads are the forecast round's Portfolio load by id, the Feature list, Portfolio metrics
   and the Delivery list. The A5 after-run checks the forecast round's load instead, and the target "0 on a Portfolio
   load" holds by construction for the endpoint.
2. **The 20 % query-time target cannot be told from noise on this data.** Each query takes less than 1 ms, so the
   wall times measure the application work around the queries more than the queries. The rows loaded are the clear
   signal: 8,043 forecast rows on the refresh path, 2,777 on the Feature list. The design's rule applies: record
   it, keep feature A for modelling, and feature B already runs whatever the payoff (maintainer, 2026-12-05).
3. **Overlap: 0 failures in 10 already today.** The delta refresh changed no items, so it barely touched the
   conflict surface. The after-run repeats the same 10 runs; the target holds if it stays at 0.

## After-run A5 (2026-12-06, `main` at `0f1d212b4`)

### Set-up

- The same method as the before-run: `lighthouse-app` (Debug, SQLite, auth off, port 5169) with EF command logging,
  started on a copy of the baseline database (`Lighthouse-kpi13-baseline/after-a5/`, taken with `sqlite3 .backup`).
  The harness is a copy of `kpi13.py` that differs only in the log file of the day and in replaying against a second
  copy of the baseline. The refresh and overlap modes made live Azure DevOps calls (maintainer yes, 2026-12-06).
- **What replay cannot count.** The forecast port reads an item's rows by a list of item ids. SQLite masks those
  parameter values, so the port's SELECTs are among the "not replayed" ones and their rows are not in the "rows
  loaded" column. They are listed apart as "port reads". That each forecast row is read once by them is proven by
  the load-shape tests (FastWithManyFeatures, `MovedRoutesLoadForecastRowsOnceScenarios`,
  `ForecastRowsAreNotLoadedUnlessAskedRelationalTest`), not by this run.

### Results

| Call | Route | SELECTs | Rows loaded (replayed) | Forecast rows on the item and unit loads | Port reads | Not replayed | Cold wall | Warm median / max |
|---|---|---|---|---|---|---|---|---|
| Feature list | `GET /portfolios/1/feature-list` | 24 | 1,635 (was 3,614) | **0** (was 2,777) | 5 | 11 | 374.3 ms | 34.8 / 72.0 ms (was 35.9 / 53.7) |
| Portfolio load (`GetById`) | `GET /portfolios/1` | 7 | 516 | **0** (was 0) | 0 | 1 | 88.3 ms | 9.0 / 9.4 ms (was 8.8 / 9.7) |
| Portfolio list | `GET /portfolios` | 9 | 637 | **0** (was 0) | 0 | 3 | 9.5 ms | 9.9 / 10.2 ms (was 9.5 / 11.6) |
| Portfolio metrics | `GET /portfolios/1/metrics/wip` | 24 cold | 782 cold (was 3,176) | **0** (was 2,394) | 4 | 10 | 107.3 ms | 12.7 / 22.1 ms (was 19.9 / 27.0) |
| Delivery list | `GET /deliveries/portfolio/1` | 10 | 17 (was 256) | **0** (was 239) | 2 | 3 | 15.9 ms | 6.0 / 6.2 ms (was 6.2 / 6.9) |
| Team refresh + its forecast round | `POST /teams/1` | about 4,050 commands | 16,501 (was 24,544) | **0** (was 8,043) | 4 | 149 | 2,511 ms | 894 / 1,098 ms `duration=` (was 914 / 1,080) |

- The refresh path loads exactly 8,043 rows fewer: the forecast rows the forecast round's Portfolio load by id used
  to carry. The round now reads the rows it replaces through the store (the 4 port reads).
- The forecast round alone: 624 ms warm median (597 to 714), was 669 ms.
- The cold Feature list is the first call after start-up (no trial call this time), so its 374 ms holds the start-up
  work and does not compare with the before-run's 108.7 ms.

### Overlap: refresh and forecast round together, 10 runs

| Measure | Result |
|---|---|
| Runs where both finished | 10 of 10 |
| `Concurrency exception occurred` warnings | 0 |
| Errors | 0 |
| Write commands per run | 3,725 to 3,821 |

### Against the agreed targets

1. **0 forecast rows on a Feature load and on a Portfolio load: met.** No item or unit read carries a forecast row
   any more; the rows are read only by the forecast port, for the items it is asked about.
2. **Warm median at least 20 % lower: not met as a whole.** Portfolio metrics is 36 % lower, the Feature list, the
   Delivery list and the refresh are within noise (3 %, 3 % and 2 %), the forecast round 7 %. As the before-run said,
   each query takes less than 1 ms here, so wall time mostly measures the work around the queries. The rows loaded
   are the clear signal, and they fell as planned.
3. **Overlap: 0 failures in 10: holds.**

## After-run B5

Not yet measured.
