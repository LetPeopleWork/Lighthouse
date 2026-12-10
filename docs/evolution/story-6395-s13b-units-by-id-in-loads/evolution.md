# Story 6395 S13 B — units are read by id, and a Portfolio no longer holds its Features

Delivered 2026-12-10. ADO #6395 (S13, aggregate boundaries in persistence), feature B: the unit side. It completes the
Story; feature A was the forecast of an item. Workspace: `docs/feature/story-6395-s13b-units-by-id-in-loads/`.

## What was delivered

Backend only. No API response, stored row or event changed, and there is no migration.

- `FeatureWork` holds only `TeamId`. `FeatureWork.Team` and `Feature.Teams` are gone; the foreign key, the cascade and
  the unique index stay. Unit names come through `IUnitReader.NamesOf`, as a `UnitNames`.
- `Portfolio.Features` is gone. Readers ask Work Items (`FeaturesOfPortfolio`, `FeaturesOfPortfolios`, and the tracked
  `EveryFeatureOfPortfolio`). The rules a Portfolio kept over its Features are in
  `Modules/WorkItems/Domain/PortfolioFeatures.cs`. `Feature.Portfolios` and the join table stay.
- Two architecture rules guard it, each with an empty list: `FeatureWorkHoldsTheLeafUnitIdArchUnitTest` and
  `PortfolioFeaturesAreReadThroughWorkItemsArchUnitTest`. Three entries left S10's list of navigations into another
  context, which now holds eight.
- KPI 13: a Team refresh loads 13,970 rows (24,544 before S13), and loading a Portfolio 233 (516 before).

## What the late checks found

The removed navigations had carried data that readers now ask for. Asking inside a loop was correct, green and slow,
so neither the value tests nor the architecture rules saw it:

- The KPI run: default-sized Features read their whole Portfolio once each, 26 times per refresh. The same code gave a
  leftover item to another Team, because the Teams came in stored order.
- The candidate review: a forecast round read every Team, with its connection, three times.

Both are fixed, each with a test that counts the reads. **For the next navigation removal (S10 B):** count the calls of
each new read, per round, when the slice is reviewed.

## Key commits

- `cd84a5a69` B1: readers use the leaf unit id, names through the unit port.
- `793fc1906` B2: `FeatureWork` holds its unit id with no navigation to the Team.
- `4ce2accec` B3: nothing outside the Portfolio reads its Features.
- `e046b53d5` B4: `Portfolio` no longer navigates to its Features.
- `7fc9ef579`, `0579964bc` the two repeated reads fixed.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because nothing a user sees or configures changed. |
| Screenshots | N/A, because no screen changed. |
| Demo data | N/A, because no stored shape changed. |
| Website assets | N/A, because no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or response shape changed; EXAMINE compared the answers before and after and found them identical. |
| Context map, `ARCHITECTURE.md` | Done, with this commit: ADR-270's "Forecast of an item" row loses its target mark, and `ARCHITECTURE.md` §8 names the two removed navigations. ADR-291's two rows were marked done with B5. No context, edge or term was added. |
| Usage-data event | N/A, because S13 is behaviour-free; nothing a user does changes, so no event can show use. |
| Mutation | Done: 93.8 % on the changed lines, the one survivor equivalent (`mutation/results.md`). It ran before `0579964bc`, which touches no file in its scope but `PortfolioFeatures.cs`, where an unused return value went. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- EXAMINE accepted E1 to E3 as met. E4 and E5 carry observation-gap waivers: no public probe prints the navigation
  list or the KPI document. A renamed or removed unit was not probed.
- A Portfolio refresh reads the Portfolio's Features about five times, a constant number; accepted and not measured.
- Three orders may follow Feature rank where they followed stored id order: a Portfolio's involved Teams, a Team's
  Features and Portfolios, and the Teams that share leftover default-size items on a Team refresh.
- Test-only members remain: the two Team overloads on `ItemForecast`, and `UnitNames.Of`.
- The KPI target of a 20 % lower warm median is not met as a whole; the rows loaded are what dropped.
