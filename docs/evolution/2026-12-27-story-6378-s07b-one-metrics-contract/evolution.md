# Story 6378 (S07b): one contract for the metrics of a unit on any level

Delivered 2026-12-24 to 2026-12-27, in two nwdes features: `story-6378-a-one-implementation` (A1 to A5) and
`story-6378-b-one-contract` (B1 to B4). Decisions, rules and level differences: `docs/feature/story-6378-s07b-metrics-composition/feature-delta.md`.

## What changed

- `BaseMetricsService`, `TeamMetricsService`, `UpperUnitMetricsService` and their two contracts are gone.
- `IUnitMetrics` and `IUnitThroughput` answer for a unit of any level. What only one level has stands in a class of its own
  (`LeafUnitThroughputMetrics`, `WorkOnFeatures`, `LeafUnitCreatedItems`, `UpperUnitItems`), and so do the sizes (`UnitSizeMetrics`).
- One class remembers answers (`UnitMetricsCaches` with `MetricsCache`), and one class computes each metric. An architecture rule holds both.
- Part B is behaviour-free. Part A changed the answers the maintainer called errors (L9, L10, L11 and the ones recorded with A1 to A5).

## Evidence

- Answers of the API before and after are identical for B1 to B4 (`metrics-answers-compare`).
- Mutation per slice: `docs/feature/story-6378-a-one-implementation/mutation/`, `docs/feature/story-6378-b-one-contract/mutation/results.md`.
- One whole-candidate review and one source-blind examination per part: the `runs/` folders and `handoff.json`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M11 followed; checked one by one in the whole-candidate review of part B. P4 was narrowed by the maintainer on 2026-12-26. The check that forbids the old names was removed before the push, as decided. |
| Docs prose | `docs/metrics/flow-overview.md`: one note on what a unit shows when nothing was closed. Nothing else a user reads changed. |
| Screenshots | N/A, because no page changed. |
| Demo data | N/A, because nothing new is shown. |
| Website assets | N/A, because no asset changed. |
| Clients (CLI, MCP) | N/A, because no route and no answer shape changed in part B. |
| Context map, `ARCHITECTURE.md` | ADR-270, `ARCHITECTURE.md`, `brief.md` and `c4-diagrams.md` name the new contracts. |
| Usage-data event | N/A, decided at DEVOPS: nothing a user does changed. |
| Expensive tests in the area | All 24 listed host-starting classes moved down, and two more found on the way (`RunChartPayloadContractIntegrationTest`, `CycleTimeDefinitionValidityIntegrationTest`). `MetricsEndpointIntegrationTest` stays: it checks the operations endpoint. No frontend file was touched. |
| Mutation | Per slice, at least 80 % on the changed files. B4 only deletes code: the run with and without the deleted tests found one lost check, which has a test again. |
| Release notes | N/A; written at /release. |

## Left open

See "Part B: what was built, and what is open for the maintainer" in `feature-delta.md`.
