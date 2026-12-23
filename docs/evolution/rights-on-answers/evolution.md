# Bug 6950: an answer names only what the reader may open

Bug of Epic 6455 (levels), decided and delivered with Epic 6349. Workspace: `docs/feature/rights-on-answers/`. Delivered
2026-12-22 in three slices through the nwdes route (rigor: not recorded).

## What shipped

- **S1:** the children of an item that the reader may not open are left out of the list and counted: "3 more items you
  can't open". Progress still counts all children.
- **S2:** names of Teams and other units that the reader may not open no longer stand in the answer to a settings save, in
  metrics, in Delivery previews and in the "Cannot forecast" reasons. A reason says how many more Teams there are.
- **S3:** "Features Worked On" and "Feature Size" of a Team leave out the Features the reader may not open and count
  them. The Team's totals stay. The item picker on the Forecasts tab leaves them out without a count.

**Commits:** `b00c73233`, `60a323f8d`, `4ab562be5`, `26ba161f5`, `f0f84aa45`, `f1010900c`, `31a4a02f3`, `8fa13a629`,
`ba64783cf` (S1 and S2); `1b4e409ce`, `1d99928ad`, `23ee525cc`, `a0ab6a95a`, `1539f36d2`, `15e583079` (S3);
`727391e20`, `a745ba8d1`, `740df958c`, `b003b8e89` (kill round); `af65364ee`, `9d95197a5` (review); `8b04cc8ca`
(examination); merged to `main` by `0bd26d710`.

## Gates

| Gate | Result |
|---|---|
| Tests | Full backend run: 19731 passed. Full frontend run: 11183 tests in 858 files passed; the run ended with exit 1 only on 26 entries of the time budget under load, none in a changed file. Build clean. 11 browser tests passed. |
| Mutation, backend | One run: 72.31 % of the changed lines (47 of 65), below the gate. Of the 18 survivors 9 are killed, 6 are gone with the code they changed and 3 are accepted. No second run, by the maintainer's rule, so there is no new score. |
| Mutation, frontend | One run: 88.42 % of the changed lines (168 of 190). |
| Model | `rights_on_answers.qnt` run and verified; all 8 mutants of the model killed. |
| EXAMINE | E1 to E7, E9 and E10 met. E8 is an observation gap, waived. Waivers are also recorded for E4 and E5; the last examination saw them met. |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M52, M54, M55, M56, M58, M59, M60, M61: followed, see `../epic-6349-shared-settings/evolution.md`. M57 is a Bug of its own (#6951). |
| Docs prose | Done in the joint pass: `docs/settings/rbac.md`, "What a reader does not see". |
| Screenshots | N/A for this fix, because with nothing left out every page looks as before. |
| Demo data | N/A, because the demo data has no reader with limited rights. |
| Website assets | N/A, because this fix changed no picture. |
| Clients (CLI, MCP) | N/A, because the clients are not a constraint (M53). |
| Context map, `ARCHITECTURE.md` | Checked: no new context, event or term. Access still answers who may read what; the answers ask it. |
| Usage-data event | N/A, because a list that leaves something out is not a use. |
| Expensive tests in the area | `PortfolioOwningTeamSaveIntegrationTest` left `HostUsersStillToMove`; its cases live at the service port. `TeamFeatureSize.Slice01TeamFeatureSizeTest` and `WorkItemEstimateApiIntegrationTest` are still on the list. Their remaining rows were planned for a test lane, and no move is recorded. |
| Mutation | Frontend met. Backend below 80 % in its only run; every survivor is closed or accepted by name in `mutation/results.md`. |
| E2E | 11 browser tests passed (54.1 s). |
| Release notes | Drafted on this branch at the maintainer's request (`68f9e1172`). |

## Knowingly open

- Bug #6951 (M57) is planned for the release after this one.
- The Team work items in the children dialog are not filtered by Team (M55), and "Features Worked On" shows 0 when its
  data could not be loaded (M61). Both stay by decision.
- Connection names in the levels overview, and refresh status and Delivery existence by number, stay as they are (M52).
- `TeamFeaturesDto` can still be built without asking for the reader's rights, because its constructor is public. The
  tests of the routes guard the two places that build it today.
