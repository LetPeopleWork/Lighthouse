# Epic 6455, feature E: every tracker and client

Delivered 2026-12-20 (slices S1 to S3 of Epic 6455 "Levels, as many as needed", Stories 6858 and 6859; the client
check of Story 6860 found nothing broken). Feature E makes each connection offer only the levels its tracker can fill:
ServiceNow fills the Team level only, Linear the first two levels, Jira, Azure DevOps and CSV every level. The
whole-candidate review was accepted at `fff1d3b94` after two findings were fixed; EXAMINE accepted E12 and E1 to E11
under the maintainer's observation-gap waiver (`bf0d0ca83`).

## What was delivered

| Slice | Delivered | Main commits |
|---|---|---|
| S1 (#6858) | Connection mapping offers a connection only the levels its tracker can fill; stored rows on levels out of reach are swept silently; a write to such a level is refused (`level-not-filled-by-connector`, 409); connection reads carry `highestFillablePlace` | `092fa5a06`, `7029226bc`, `5a9c8b3b9`, `02985754c`, `7b66edfb7` |
| S2 (#6858) | The create and edit forms of a unit offer only the connections that can fill its level, filtered by the level's place; when none can, the form says which tracker fills what and which trackers to add (from the supported-tracker data); a failed load shows "Could not load the connections. Reload the page to try again."; the server refuses the rest (`level-not-filled-by-connection`, 409) | `24bbab2b6`, `837744656`, `c4ddbd5f4`, `d37f0d4c7`, `3ba866f47`, `d46e3a11f`, `09311aead`, `1ffac3849` |
| S3 (#6859) | CSV items on every level pinned by an acceptance test; the CSV connector tests run without a host; the CSV page explains any number of levels | `25d3f9184`, `f39f819ae` |
| Close-out | One name for each tracker ("CSV", "Azure DevOps"); the same level word before the upgrade in the reach and the refusal | `bbccd6801`, `5b5cd3248` |

Decisions DL13, DL14, DL28 to DL30, DE1 to DE6 and host rulings H1 to H9 in
`docs/feature/epic-6455-e-every-tracker-and-client/feature-delta.md`.

Mutation: per slice in `docs/feature/epic-6455-e-every-tracker-and-client/mutation/results.md`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited: DL13 (no level-number branch; the place is compared in one function per stack), DL14 (touched Team/Portfolio names renamed or left with reason: `EditUpperUnit.tsx`, imported by its oracle), DL28 (Linear two levels, ServiceNow one), DL29 (adding a level never blocked), DL30 (silent delete by the sweep), DE1 (K1 to K3 as sketched), DE2 (no handling for an existing unit on an unfillable level), DE3 (no client change), DE4 (the load-failure text), DE5 (rigor), DE6 (no CI timing costs), the joint finalize with Epic 6349 (docs prose and screenshots), the S3 CSV page kept in the slice (maintainer 2026-12-20), the observation-gap waiver of E1 to E11 (maintainer 2026-12-20). The candidate review found no departure. |
| Docs prose | Done for CSV: `docs/concepts/worktrackingsystems/csv.md` rewritten for any number of levels (S3, kept in the slice by the maintainer). The rest (Connection mapping on levels, the create form) is deferred to the joint 6455+6349 docs pass (maintainer 2026-12-20). |
| Screenshots | Deferred to the joint 6455+6349 finalize (maintainer 2026-12-20). Affected: the Connection mapping and the create-unit wizard screenshots. |
| Demo data | N/A, because the demo data builds one CSV connection (`DemoDataFactory.cs:110`), which fills every level; nothing in the demo is hidden or refused by this feature. |
| Website assets | N/A, because no asset under `docs/assets/` changed (the screenshots are deferred). |
| Clients (CLI, MCP) | N/A, because the client check (`24f7f9c09`) found every route and field the CLI and MCP use still answering on levels 1 and 2; `highestFillablePlace` is additive and old clients ignore it. |
| Context map, `ARCHITECTURE.md` | Done in S1: ADR-270 gains the "Level reach" glossary row and the conformist edge from Organisation set-up to Tracker integration; `ARCHITECTURE.md` section 4 matches. The candidate review checked both against what shipped. |
| Usage-data event | N/A (DEVOPS 2026-12-19): the feature narrows choices a user already has and adds no new action. |
| Expensive tests in the area | `CsvWorkTrackingConnectorTest` moved down (S3) and `S2_ConnectionListPayloadShapeTests` moved to the connection read wire contracts (S1); both lines are off `HostUsersStillToMove`. Stay, with reason: `CsvDemoJourneyWithStateMappingTest` (CSV code not changed), `ConnectorsWithoutDependenciesTest` (not edited; its move runs in a later test lane), `S16_ValidateEndpointAccessTests` (the validate route's access rules did not change). The two connection mapping wire contracts stay wire contracts. |
| Mutation | Done: S1 backend 93.33 % on changed lines (whole files 77.91 %, older migrator survivors listed); S2 backend 100 % and frontend 86.77 % on changed lines; S3 N/A (no production code). Close-out fixes: backend 100 % and frontend 100 % on changed lines (results.md, "Close-out"). |
| Release notes | N/A; written at /release. |

## Knowingly open

- The create wizard shows connections that map no item types on the level yet; the save is then refused with the item-type refusal. A hint on the connection step is a candidate follow-up.
- Per-tracker default item types (Jira "Story", not "User Story") are Story #6750, in the next Epic.
- The S3 oracle copies set-up helpers that three other acceptance tests also hold (oracle review F1); sharing them is a test refactor for later.
- Older mutation survivors: the `OrganisationStructureMigrator` failure paths (S1) and 45 older lines of the four unit endpoint files (S2), listed in results.md.
