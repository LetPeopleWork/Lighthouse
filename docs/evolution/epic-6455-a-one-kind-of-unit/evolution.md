# Epic 6455, feature A: one kind of unit

Delivered 2026-12-13 (slices A2 to A5 of Epic 6455 "Levels, as many as needed"). Whole-candidate review and EXAMINE
passed; five EXAMINE rows were waived by the maintainer (`73258dc82`).

## What was delivered

| Slice | Delivered | Main commits |
|---|---|---|
| A2 | One `Units` table keyed by level and number, one counter for the numbers; stored rows say the level of their unit; the old unit tables are unread; the upgrade notes say the upgrade has a short outage | `b93c8f461`, `2b2eb15ad`, `e3a51f28a`, `52ef155c3`, `d364c3bee` |
| A3 | One item holder: an item above the Teams is held by one upper unit, and the other unit that reads it says which (Work Items `IItemHolders`) | `108012271` |
| A4 | One set of unit API routes: any unit on any level through `/api/v1\|latest/levels/{level}/units/{unit}`; the old Team and Portfolio routes forward to them and are deprecated | `e7382f692`, `34d73a48d`, `70aa851e1`, `ed40145a5` |
| A5 | One kind of page address and one frontend `UnitService`: every unit page lives at `/levels/{level}/units/{unit}`, old links redirect, and the pages read and save through the unit service | `d875f8124`, `342efb99d`, `7b7d45540` |

Mutation: backend gates met per slice (`results-6838.md`, `results-6839.md`, `results.md` under
`docs/feature/epic-6455-a-one-kind-of-unit/mutation/`); frontend final run over the fixes after the A5 run: 84.38 %
(`results-6840.md`, commit `59b09cce6`). The backend has no change after the unit routes run.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done in this commit: `docs/concepts/api-versioning.md` names the unit routes and marks the `/teams` and `/portfolios` routes deprecated; `docs/settings/usagedata.md` gives the real page address form and says the label list is unchanged. A search of `docs/` for page addresses and API routes found no other page outside feature workspaces and ADRs. |
| Screenshots | N/A, because no visible page changed: only the addresses behind it moved and old links redirect. The `@screenshot` tests navigate through the UI, and the page objects follow the new addresses (A5 migrated them), so none needs a re-run; none was run. |
| Demo data | N/A, because feature A adds nothing a user sees that demo data must show; units keep their numbers and names. |
| Website assets | N/A, because no asset under `docs/assets/` that the website hot-links changed. |
| Clients (CLI, MCP) | N/A now: the deprecated `/teams` and `/portfolios` API routes still answer, and they are removed with Epic #6749, which also changes the MCP and may retire the CLI; the client change follows there. |
| Context map, `ARCHITECTURE.md` | Done in this commit: ADR-270 (Organisation set-up context row, Level glossary row, data ownership row) and `ARCHITECTURE.md` module 4 now say one `Units` table, the item holder, the unit routes and the unit page address. A third level and the new-level events stay "target only" (feature B). |
| Usage-data event | N/A, because no new event: the usage-data keys of the unit pages were kept equal, so the page labels in `docs/settings/usagedata.md` are unchanged. |
| Mutation | Done: see above, 84.38 % on the frontend fixes (gate 80 %); backend N/A for the final run, as it had no change after its slice runs. |
| Release notes | N/A; written at /release. |

## Knowingly open

From the wrap-up list in `docs/feature/epic-6455-deeper-hierarchies/feature-delta.md` (DESIGN decisions, A4 and A5 sections):

- The reminder Story to drop the two old unit tables a few weeks after the upgrade (DD3).
- The deprecated Team and Portfolio routes: removal is a Story under Epic #6749, together with the client change.
- Rights on a third level: B2 maps every level above 1 to the upper-unit rights, C2 replaces it (decided 2026-12-13).
- The four wide unit endpoint classes (17, 14, 19 and 15 constructor parameters) split by capability when C1 to C3 add the next unit controllers.
- Old actions with no unit route (`forecast-filter/schema`, `size`, `update-all`, `refresh-all`, `validate`) get a unit route, or stay, in the slice that owns their area.
- Names still carrying Team or Portfolio (DD21, DL7): `TeamDetail.tsx`, `TeamFeatureList.tsx`, `EditTeam.tsx`, `PortfolioDetail.tsx`, `EditPortfolio.tsx`, `PortfolioFeatureWipQuickSetting.tsx` and their test families; the `api: "teams" | "portfolios"` prop of `DataOverviewTable` and `RowActionsCell` (becomes a level); the stub `mockUpdateTeamData`; the mock `unitServiceOverTheOldOnes`.
- `getTeams`, `getPortfolios`, `createTeam`, `createPortfolio`, `getTeamSettings` and `getPortfolioSettings` on the old frontend services have no production caller, but about 45 test files still stub them; they go with the test rewrite, at the latest with Epic #6749.
- `UnitDetail` dispatches by level to the old leaf and upper pages; one composed unit page goes to B2.
- Five frontend mutation survivors in the final run, accepted (`results-6840.md`).
