# Story 6750 — a new connection starts with its tracker's own types per level

Epic 6349 Story S5. Workspace: `docs/feature/story-6750-wizard-types-per-level/`. Delivered 2026-12-21 in two slices
through the nwdes route (rigor standard: Sonnet builds, Haiku reviews; M43).

## What shipped

- **S5.1:** the create-connection wizard has a step "Item types per level". It proposes a fixed list per tracker
  (Jira Story + Bug and Epic; Azure DevOps User Story + Bug and Feature; ServiceNow Incident on the Team level only;
  levels 3 and higher empty). Linear and CSV skip the step. The chosen lists are written after the connection by
  `PUT connection-mappings/{id}/starting-types`, so the OAuth path (draft connection first) gets them too.
- **S5.2:** the Levels table has a "Mapped" column. A level that no connection maps reads "not set up yet" with a
  link to Connection mapping; it reads its own route `GET levels/mapped-on`, so the table stays visible with
  "Could not read" and Try again when that read fails.

Departures from the Epic design, decided in the feature's design: a separate starting-types call instead of a field
on the create request (the OAuth path saves a draft first); a separate mapped-on route instead of a field on
`GET levels` (the failure look of the approved sketch); the existing written-by-admin origin, no new value.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M17 (fixed lists), M24 (marker), M30 (no ServiceNow type on level 2), M42 (sketch U5), M45 (ServiceNow shows only the Team row, a departure from the sketch the maintainer confirmed), M46 (EXAMINE gaps waived): followed. |
| Docs prose | Deferred by the maintainer to the joint docs pass of Epics 6455 and 6349 at the release after 6349. Pages: the connection wizard and Structure & terms (Levels table). |
| Screenshots | Deferred to the same release pass: the wizard's new step, the Levels table's Mapped column. |
| Demo data | N/A, demo connections are seeded, not created through the wizard. |
| Website assets | N/A, no asset changed. |
| Clients (CLI, MCP) | N/A, the new routes are additive and no client reads them. |
| Context map, `ARCHITECTURE.md` | Checked: no new context, edge or event; ADR-270 and `ARCHITECTURE.md` §4 still match. |
| Usage-data event | N/A (DV14): `WorkTrackingSystemConnected` and `TeamCreated` already count the flow. |
| Expensive tests in the area | The connection tests that walk the wizard were migrated, not moved down; no host-starting class was added. |
| Mutation | Backend 83.89 % first run, changed lines 98.73 % after one kill round; frontend 69.26 % first run, 82.10 % after one kill round; `mutation/results.md` lists the open survivors (`CreateConnectionWizard.tsx`, `ItemTypesPerLevelStep.tsx`). |
| E2E | ADO, Jira, CSV and the unit-on-any-level specs green on a throwaway instance (6/6) after the ADO spec added Epic in the new step; ServiceNow runs in CI only (no credentials on the dev machine). |
| Release notes | N/A; written at /release. |
