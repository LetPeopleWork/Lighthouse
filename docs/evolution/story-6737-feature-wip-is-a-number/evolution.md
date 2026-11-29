# Story 6737 — Feature WIP is a plain number

Delivered 2026-11-29. ADO #6737, child of Epic 6474, closed after CI run 46279747347 went green for `03a00baf6`.
Workspace: `docs/feature/story-6737-feature-wip-is-a-number/`.

## What was delivered

The maintainer decided on 2026-11-29 to remove two Team settings: the Feature WIP auto-adjust, which was hardly used,
and the "Use Feature WIP" checkbox, which switched nothing off because the forecast already read a stored 0 as 1.

- **Feature WIP is one whole number of at least 1, default 1.** It is a Forecasting domain value, `FeatureWip`, with
  `Least = 1`. A save or create below it is refused with a 400 `team-feature-wip-refused` and saves nothing.
- **No auto-adjust.** A refresh no longer changes a Team's Feature WIP. The API still accepts
  `automaticallyAdjustFeatureWIP` (now optional), ignores it, and answers it as false.
- **Upgrade.** An expand-only migration (`FeatureWipIsANumber`, SQLite and Postgres) lifts a stored Feature WIP below 1
  to 1 and switches the auto-adjust flag off, in the Team columns and the leaf-capacity records. Auto-adjusted Teams
  keep their last value. No column is dropped.
- **UI.** Team settings and the create wizard show one Feature WIP number field in the instance's own terms. The
  portfolio quick setting and the Team metrics view follow.

It also removed the defect that Epic 6474 slice 07 had found: the auto-adjust wrote only the Team column while settings
already read the leaf-capacity record.

Commits: `71d6ded63` design, `ccbb378a0` and `bfbaec9e6` oracle, `d71e62390` feature, `95dd1c921` host fixtures mock
the forecast-throughput overload (a slice 07 test defect found on the way), `490236e91`, `22030724c`, `a7ed7aa01`
refactors, `4ca31e268` mutation tests.

## Gates

Backend `dotnet test` (filtered) 16,035 passed and 0 failed; `pnpm test` 10,602 passed; `dotnet build` and
`pnpm build` with 0 warnings; Playwright set-up basics 7 of 8 (ServiceNow needs its password variable locally).
Whole-candidate review accepted with no findings. EXAMINE accepted: E2 and E4 met on the live API, and the six
expectations no declared probe could observe were waived by the maintainer, each with the tests that cover it.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done in `d71e62390`: `docs/teams/edit.md`, `docs/portfolios/detail.md`, `docs/concepts/howlighthouseforecasts.md` lose the "Use Feature WIP" and auto-adjust wording. |
| Screenshots | N/A: no screenshot shows the Feature WIP controls (`teamdetail.png` and `portfoliodetail.png` checked; the images in `docs/teams/edit.md` show other editors). |
| Demo data | Done: demo Teams now carry the default Feature WIP of 1 instead of 0, which forecasts the same; the demo data tests pass in the backend gate. |
| Website assets | N/A: no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A: the clients only read `featureWip` and never write team settings or the auto-adjust field; a Feature WIP that is always at least 1 reads as a limit, as before. No release needed. |
| Context map, `ARCHITECTURE.md` | N/A: ADR-270 already places Feature WIP in Forecasting's leaf capacity and never mentions the auto-adjust; no new term, edge or domain event. |
| Usage-data event | N/A, as DEVOPS answered: the Story removes a setting and adds nothing a user starts. |
| Mutation | Done in `4ca31e268`: backend **88.89 %**, frontend **85.71 %**, both on the lines this Story changed. Justified survivors in `docs/feature/story-6737-feature-wip-is-a-number/mutation/results.md`. |
| Release notes | N/A; written at /release. |

## Decisions taken in AFK mode, worth a look

- **The 400 refuses a client that leaves `featureWIP` out**, because the field reads 0 then. This follows the rule that
  Feature WIP is a whole number above 0.
- **The refusal's title and detail text are not pinned by any test**, only its code; the mutation round added a unit
  test for the refusal's wording.
- **`/teams/validate` does not apply the refusal**; create and save do.
