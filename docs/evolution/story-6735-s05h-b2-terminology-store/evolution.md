# Story #6735 S05h feature B2 — the terminology table is reached through named ports

Delivered 2026-12-02 (AFK run, rigor standard), one nwdes feature with one slice:
`docs/feature/story-6735-s05h-b2-terminology-store/`. It closes Story 6735, after features A
(`docs/evolution/story-6735-s05h-a-small-table-ports/`) and B (`docs/evolution/story-6735-s05h-b-small-table-ports/`).

## What changed

`TerminologyService` and `LevelTerminologyRows` (added by Epic 6474 feature C to keep the level words in step with
a level write) took the generic `IRepository<TerminologyEntry>`. Organisation set-up now has two ports, each with
only the members its caller uses:

- `ITerminologyRows` (`AllById`, `FindByKey`): tracked reads, the key condition sent to the database.
  `LevelTerminologyRows` changes a row's value through it; the structure save of the same scope commits it.
- `ITerminologyStore : ITerminologyRows` adds `Save`, for `TerminologyService`.

One adapter, `TerminologyStore` in `Adapters/Persistence`, serves both, registered once per scope.
`TerminologyRepository` is deleted. `TerminologyPortsArchUnitTest` refuses any new production caller of the
generic repository. With it, none of the eleven small tables of Story 6735 is reached through a generic repository
outside the composition root and the persistence adapters.

## Commits

| Commit | What |
|---|---|
| `e9a5ca443` | `test(persistence)`: the rule, the store's unit and parity tests (RED) |
| `03f56d14c` | `refactor(persistence)`: the callers move to the store; the repository goes; tests migrated |
| `95a14ff96` | `refactor(persistence)`: the level rows read through the narrower `ITerminologyRows` |
| (+ records) | product, design (two revisions), expectations, oracle reviews, slice reviews, mutation, candidate review, EXAMINE, this finalize |

## Gates

- Oracle review: accepted; re-approved twice on current bytes (after the design added three supports, and after
  the crafter migrated them). Finding F1 (no positive control in the oracle) closed by a host decision: the shared
  rule's positive control lives in `BlackoutPortsArchUnitTest`.
- Slice review: rejected once (the level rows were handed `Save`, which they do not use), accepted after the
  `ITerminologyRows` split. The member set of each caller is checked by review, not by an oracle row, as in
  features A and B (host decision).
- A deliberate break (filtering in memory instead of in the database) turned the parity SQL test red on both
  providers.
- Architecture classes for Organisation set-up and the small-table rules: 309 of 309.
- Mutation: 100 % (22 of 22) on the three changed files.
- EXAMINE: the rule (2 of 2), the store tests (9 of 9) and `RenameLevelTest` (219 of 219) pass through the
  admitted probes, but no probe shows a caller's port, the SQL, the row order, a screen, a payload or a usage event,
  so E1 to E6 are observation gaps. The maintainer waived them on 2026-12-02 and the examination closed accepted.
- Full filtered backend suite beside EXAMINE: 17,187 passed, 0 failed; `dotnet build` 0 warnings. Frontend `pnpm test`
  (10,692 passed) and `pnpm build` clean.

## Knowingly left open

- The design document says the placement-list entries for `TerminologyRepository.cs` move to the adapter path;
  the code removes them, which is correct. The candidate review noted the wording (non-blocking); it stays in the
  archived feature workspace.
- `TerminologyStoreTest` reaches the store by reflection, scaffolding from the RED; typed calls would change an
  approved oracle support.
- The small-table parity classes, now one more, run over the per-class CI time budget.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because nothing a user sees, sets or reads changed. |
| Screenshots | N/A, because no screen changed. |
| Demo data | N/A, because the demo data writes terminology through the seeder, which takes the context directly and is unchanged. |
| Website assets | N/A, because no file under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no API route or DTO changed. |
| Context map, `ARCHITECTURE.md` | ADR-270 unchanged: no context, term or edge changed (Terminology was already Organisation set-up's). `ARCHITECTURE.md` §8 gains one bullet: the small tables are reached only through named ports, guarded per table. |
| Usage-data event | N/A, because a behaviour-free persistence move gives users nothing new to use. |
| Mutation | Done: 100 %. Frontend N/A, no frontend file changed. |
| Release notes | N/A; written at /release. |
