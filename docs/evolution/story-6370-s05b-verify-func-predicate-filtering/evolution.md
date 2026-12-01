# Story #6370 S05b — lookups by condition filter in the database

Delivered 2026-12-01 (AFK run, rigor standard), one nwdes feature with one slice:
`docs/feature/story-6370-s05b-verify-func-predicate-filtering/`.

## What changed

`IRepository<T>.GetByPredicate` and `Exists(condition)` took a `Func`, which binds to `Enumerable`: every lookup read
the whole table and tracked every row, and the `FeatureRepository` override read all Features with their graph before
keeping one. Both members now take an `Expression`, so EF sends the condition as a `WHERE` and tracks only the match;
the Feature lookup reads one Feature's graph. Callers compile unchanged. Two consequences, both pinned on SQLite and
Postgres:

- A condition EF cannot translate is refused (`InvalidOperationException`) instead of being answered in memory.
- The answer comes from the stored rows: an unsaved edit of a condition column in the same scope is not seen. No
  production caller looks up after such an edit.

Payoff on the dev database backup: a Feature lookup inside the refresh loop read 121 Features with 4,820 simulation
results per call; snapshot lookups read up to 1,100 rows. Each now reads one row or one graph.

## Commits

| Commit | What |
|---|---|
| `1b2cd5a44` | `perf(persistence)`: the signature change, the provider oracle, the architecture guard, 16 test classes retyped |
| `9b7181372` | `test(persistence)`: exactly one statement per lookup; the Feature graph pinned |
| `055330ba0` | `docs(persistence)`: ARCHITECTURE.md §8, review and mutation records, payoff |
| `cb78b2937` | `test(persistence)`: the lookup answers from the stored rows after an unsaved edit |
| (+ records) | candidate review, EXAMINE, this finalize |

## Gates

- Oracle review: accepted after one round (untranslatable-condition case added).
- Embedded slice review: accepted after one round (exact statement count, Feature graph).
- Whole-candidate review: accepted after one round (unsaved-edit parity, decision recorded).
- EXAMINE: accepted. E6 met; E1–E5 unmet as observation gaps (no declared command shows SQL or tracked rows), waived by
  the maintainer on 2026-12-01.
- Full filtered backend suite on the rebased candidate: 16,511 passed; the 2 licence tests that need the gitignored
  fixture passed once it was copied in (2/2). `dotnet build` 0 warnings.
- Mutation: every mutant on the changed lines killed (3/3); survivors are on untouched lines (`mutation/results.md`).

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because no user-visible behaviour, setting or page changed. |
| Screenshots | N/A, because nothing a user sees changed. |
| Demo data | N/A, because the demo data does not show persistence internals. |
| Website assets | N/A, because no file under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or payload changed. |
| Context map, `ARCHITECTURE.md` | ADR-270 unchanged (no context, term or edge changed). `ARCHITECTURE.md` §8 gained the persistence bullet; §4 unchanged. |
| Usage-data event | N/A, because the change is behaviour-free for users (DEVOPS). |
| Mutation | Done, backend: 3/3 on the changed lines. Frontend N/A, no frontend file changed. |
| Release notes | N/A; written at /release. |

## Left open

- An examine probe surface for persistence lookups (statement text, tracked rows) would let EXAMINE observe E1–E5
  next time instead of a waiver.
- The private statement-recording interceptor now exists in a tenth test class; extracting one shared helper is a
  separate improvement item.
- The provider oracle class takes 30–55 s, mostly the Postgres container start; not measured against the per-class
  budget.
