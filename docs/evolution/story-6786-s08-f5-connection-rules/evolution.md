# Story 6786 S08-F5 — The connection rules have one home each

Delivered 2026-12-11. ADO #6786, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6786-s08-f5-connection-rules/`.

## What was delivered

Backend only, behaviour-free, with no migration.

- **S1. The connection answers for its own write-back mappings.** `WriteBackMappings` holds the rule, and
  `WorkTrackingSystemConnection.WriteBackMappingRefusals()` asks it. Creating and updating a connection call that;
  the helper under `API/Helpers` is gone.
- **S2. `ConnectionInUsePolicy`.** Tracker integration decides whether a connection may be deleted. It asks
  Organisation set-up's `IUnitReader` whether a unit uses the connection.

## What was learnt

- Creating a connection had no test of the mapping rule at all, and the update's tests pinned only the status.
- An oracle that builds a controller over mocks has to resolve concrete services too; S2 gave the controller one, and
  S1's oracle had to follow.

- EXAMINE: three expectations met; three are observation gaps, waived by the host under the maintainer's permission.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | N/A, because no stored shape changed. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | Done: ADR-270 and ADR-291 name the new types. `ARCHITECTURE.md` names neither rule. No context or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: 100 % of 38 mutants (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- A Team or Portfolio put on a connection between the check and the delete is not guarded (maintainer, 2026-12-10).
