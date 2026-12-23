# Story 6738: the same day gives the same forecast

Worked on directly, without waves: a change of about ten lines, no API, page or database change.

## Maintainer decisions

| Decision | What shipped |
|---|---|
| The instance's current day is the starting number of every run | `DrawStreamFactory` reads it from the instance clock |
| A Team's draws are placed by its name, not its database id; two Teams with one name are accepted | `ForecastRunPlan` hashes the name |
| The benchmark baseline may be re-recorded, because the address of the draws changed on purpose | Re-recorded once; with the id put back the old file still matched exactly |

The level is not part of a draw's address, because only Teams draw.

## How the recorded numbers were checked

Recorded forecasts in the tests changed. Before they were renewed, the percentiles of the stream were compared with
an independent generator, for ids and for names over 12 days: the same percentiles, and no correlation between days or
Teams beyond noise. The largest single move, a predictability score from 0.82 to 0.63, is in a test with 20 runs; with
200,000 runs the score of that kind of history is about 0.70.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | All followed, see above |
| Docs prose | Done: `docs/concepts/howlighthouseforecasts.md`, "Same Day, Same Forecast" |
| Screenshots | N/A, because no page changed |
| Demo data | N/A, because it holds no forecasts of its own |
| Website assets | N/A, because no image changed |
| Clients (CLI, MCP) | N/A, because no route or DTO changed |
| Context map, `ARCHITECTURE.md` | ADR-270 N/A, because no concept or edge is new; `ARCHITECTURE.md` and ADR-154 updated |
| Usage-data event | N/A, because there is nothing a user does with it |
| Expensive tests in the area | N/A, because the new tests start no host and no host test changed its subject |
| Mutation | See `docs/feature/story-6738-same-day-same-forecast/mutation/results.md` |
| Release notes | N/A; written at /release |
