# Story #6373 S05e — Connections are reached through two ports

Delivered 2026-12-02 to 2026-12-03 (AFK run, rigor standard), one nwdes feature with three slices:
`docs/feature/story-6373-s05e-connection-ports/`.

## What changed

Fifteen production types read or wrote connections through `IRepository<WorkTrackingSystemConnection>`, with queries,
conditions and writes open to every caller. Tracker integration now publishes two ports in its `Contracts`:
`IConnectionReader` (`Find`, `Exists`, `All`, with no query or condition) and `IConnectionStore` (`Add`, `Update`,
`Remove`, `SaveChanges` and the edit-path concurrency token). Their adapters sit on the existing repository, so the rows,
their order, the loaded options, the tracking, the token checks and the secret encryption on save stay as they were.
Organisation set-up, connection health, OAuth, the forecast updater, the demo backfills, the connection and wizard
controllers, the owner-setting refusals, the Team and Portfolio controllers and the demo reset all moved onto them.
`NoOneReachesTheConnectionTableExceptThePortsArchUnitTest` keeps it so over the whole assembly: only `Program`,
Tracker integration's persistence adapters and the repository class itself may touch the connection repository.

No behaviour change for users.

## Slices

| Slice | What | Main commits |
|---|---|---|
| S1 | The two ports; set-up and the single-connection controller use them | `e16fea998` (oracle), `bc54cb60a` |
| S2 | Connection health, OAuth, the forecast updater and the demo backfills read through `IConnectionReader` | `14574b0a3` (oracle), `b9b459eb0`, `7a8f2e6f3` |
| S3 | The connection and wizard controllers, the refusals, the Team and Portfolio controllers and the demo reset; the whole-assembly guard | `d6a9f1cc2` (prefactoring), `63ae1183c` and `4af571b15` (oracle), `06ee35126`, `4cb1b9ab8` |
| Final refactor | Fast tests for connection health on its service port; oracle comments without internal labels; ADR-270 in line with what shipped | `7e8a6949a`, `bfcc61298`, `51103eae9`, `39d4be913` |

## Gates

- Oracle reviews S1 to S3 accepted (S3 after one rejection: the guard allowed every module's persistence adapters, and
  the six consumers had no named public observation). S1 to S3 re-approved the typed-call change to `UnitPorts.cs`
  before the candidate close.
- Embedded slice reviews S1 to S3 accepted (S2 and S3 after one rework each). S3's rework: the Tracker integration
  boundaries test now leaves out an edge into the two published ports instead of listing each caller, so seven entries
  came off a list that only shrinks.
- Whole-candidate review: rejected once (ADR-270 still described the removed connection-repository edges), fixed in
  `39d4be913`, then accepted.
- EXAMINE derived indeterminate: no admitted public probe observes these structural, behaviour-free promises. E1 to E3
  were waived as observation gaps under the maintainer's standing decision for the Stories of Epic 6507 (2026-12-02),
  each naming the tests that cover it.
- Full filtered backend suite: 17,714 passed at the S3 push (`cf100d0e5`); again 17,717 passed on the final candidate (`f31d35659`); `dotnet build` with no warnings.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because no page, setting or user-visible behaviour changed. |
| Screenshots | N/A, because nothing a user sees changed. |
| Demo data | N/A, because the demo data does not show persistence internals; the demo reset now replaces connections through the ports, pinned by `LoadingDemoDataReplacesTheStoredConnectionsTest`. |
| Website assets | N/A, because no file under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or payload changed. |
| Context map, `ARCHITECTURE.md` | Done. ADR-270: the Tracker integration row, the Organisation set-up → Tracker integration edge (now a code edge through the published ports), R-T4, R-T6 and R-T8 (`39d4be913`). `ARCHITECTURE.md` §4 and §8 (`7e4067a09`); §6 and §7 needed no edit. Catalogue S05e row updated in this commit. |
| Usage-data event | N/A, because the change is behaviour-free for users (DEVOPS). |
| Mutation | Done per slice on the backend lines each slice changed: S1 and S2 every reached mutant killed, S3 15/15. Final run on `ConnectionHealthService` (its S2 lines had no fast test until the final refactor): every scoreable mutant on those lines killed; survivors elsewhere in the file recorded in `mutation/results.md`. Frontend N/A, no frontend file changed. |
| Release notes | N/A; written at /release. |

## Left open

- `ConnectionSaveService` holds six collaborators; the reader and the store stay two, because they are two published
  contracts and grouping them would only hide the count.
- The whole-candidate reviewer asks the maintainer to confirm that leaving out edges into the two published ports in the
  Tracker integration boundaries test fits ADR-268's "lists are never loosened" (the list shrank by seven; the
  alternative was moving the ports to Organisation set-up's `Contracts`).
- `NoOneReachesTheConnectionTableExceptThePortsArchUnitTest` scans references to the connection repository only; a
  direct `LighthouseAppContext` set access is outside its scan.
- `UnitPorts.cs` now calls the ports by type, so a later port member must exist before any test using it compiles.
- An examine probe for persistence paths would let EXAMINE observe E1 to E3 instead of a waiver.
