# Story 6782 S08-F1 — Unit settings check themselves

Delivered 2026-12-11. ADO #6782, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6782-s08-f1-unit-settings/`.

## What was delivered

Backend only, behaviour-free, with no migration. Three settings of a Team or Portfolio became values that refuse what the
rules forbid when a save builds them. The stored settings never refuse, so an old unit that breaks a rule still loads.

- **S1. `StalenessThresholds`**, with `InvalidValueException`, `InvalidValuesException` and the filter that answers them
  with a 400. The next Stories use both.
- **S2. `StateMappings`**: every broken rule in one list, in the order the settings page showed before.
- **S3. `CycleTimeDefinitions`**, for a Team with a premium license.

The three validators under `API/Helpers` are gone.

## What was learnt

- `Models` may not see an API DTO, so a value takes model types and the API maps. An oracle that offered the DTO pushed
  the craft into letting the DTO inherit from the model; the host stopped that, because it ties the answers to the model.
- A value should hold what it was given. Numbering new cycle times inside the check used the Team the checks had read,
  not the one being saved. The Team now numbers what it takes.
- A read member for each value was designed, but two of the three had no reader. They were not built.
- EXAMINE: four of five expectations met. The fifth, that old settings which break a rule keep working, is an observation
  gap; the host waived it under the maintainer's permission, naming the tests that cover it.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | N/A, because no stored shape changed. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | Done: ADR-291 rows 8 to 12. No context or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: 95.4 % of 196 mutants (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- A Team created without a premium license stores the cycle times it was sent without checking them. That is as before.
- The rule sets and the throughput window (ADR-291 rows 8 and 10) were not moved. Whether they ever are is the
  maintainer's decision.
