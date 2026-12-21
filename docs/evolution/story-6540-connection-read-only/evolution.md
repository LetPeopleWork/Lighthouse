# Story 6540 — reading one connection no longer writes

Improvement item under Epic 6508 (thin services and controllers), run before Epic 6349 (its M12). Workspace:
`docs/feature/story-6540-connection-read-only/`. Delivered 2026-12-21 in one slice through the nwdes route
(rigor standard: Sonnet builds, Haiku reviews).

## What changed

Before: `GET worktrackingsystemconnections/{id}` registered drifted predefined additional fields and saved the
connection, so a read changed stored data. After: the connection owns the rule (`RegisterPredefinedFields`, one
dedup key); the GET serves a pure projection; registration runs on create, on save (`ConnectionSaveService`) and once
per connection at start (`PredefinedAdditionalFieldsSeeder`, behind the published port `IPredefinedAdditionalFields`
in Tracker integration). The Jira sync's in-memory copy of the rule is gone. Ratchet:
`ConnectionReadsWriteNothingArchitectureTest` (no GET action reaches a connection-store write; empty baseline).
Visible difference: the connection's concurrency token no longer moves on the first read.

Commits: f227e224b (slice) .. 0d4d23b80 (mutation record).

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M12 of Epic 6349 (run before the Epic): followed. EXAMINE rows E1-E5 waived by the maintainer (2026-12-21, observation gap: no public probe shows the GET's stored rows). The published port and the seeder placement were forced by the module boundary rule; recorded in the design, ARCHITECTURE.md and ADR-270, not objected to. |
| Docs prose | N/A, because the change is behaviour-free for users. |
| Screenshots | N/A, nothing a user sees changed. |
| Demo data | N/A, no data shape changed. |
| Website assets | N/A. |
| Clients (CLI, MCP) | N/A, the GET answer's shape is unchanged. |
| Context map, `ARCHITECTURE.md` | Done in bf797f232: the port and the seeder are named in ARCHITECTURE.md and ADR-270. |
| Usage-data event | N/A, behaviour-free. |
| Expensive tests in the area | One redundant host row removed (004a0f404); `Slice05PredefinedFieldTest` stays on `HostUsersStillToMove`, because its remaining wire rows need a host. |
| Mutation | Backend, changed lines 89.66 % after one kill round (whole files without the 4,000-line Jira connector 88.0 %); `mutation/results.md`. Frontend N/A, no change. |
| Release notes | N/A; written at /release. |
