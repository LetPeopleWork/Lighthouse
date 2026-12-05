# Story #6375 S05g — Persistence is reached by role; the generic repository is an adapter detail

Delivered 2026-12-04 to 2026-12-05 (AFK run), as two nwdes features of five slices each:
`docs/feature/story-6375-s05g-getallbypredicate-protected/` (A) and
`docs/feature/story-6375-s05g-b-roles-without-irepository/` (B). Decision record:
[ADR-290](../../product/architecture/adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md),
Accepted at this finalize; [ADR-163](../../product/architecture/adr-163-archived-deliveries-excluded-by-narrowed-port.md)
moved to Accepted with a line pointing to it.

## What changed

**A: no caller asks for a condition.** About thirty production call sites passed a condition to a repository through
`GetAllByPredicate`, `GetByPredicate` or `Exists(Expression)`. Each now calls a named read on the repository that owns
the table, written in the owner's words and returning an answer, never a query or an expression. The three condition
members left `IRepository<T>` and are `protected` on `RepositoryBase<T>`, so the compiler refuses any outside call, and
the source-text scan that listed the callers retired. The earliest close of a Portfolio's Features became a `MIN` in the
database.

**B: role ports declare only what their consumers use.** The fourteen role ports (Flow metrics snapshots, Work Items,
Feature and Portfolio, Delivery, delivery metric snapshot and API key) stopped extending `IRepository<T>` and declare
only the members their consumers call. `IRepository<T>` is now `internal`: the contract of `RepositoryBase<T>`, the
repository classes, the persistence adapters and the composition root (`Program` and the module registration classes).
Tests still reach it through `InternalsVisibleTo`, and Moq through `InternalsVisibleTo DynamicProxyGenAssembly2`. The
refresh scan of the Team, Portfolio and forecast updaters and the free-tier licence check now read through
`IUnitReader` (two new members, `TeamCount` and `PortfolioCount`, counted by the database). The generic
`ApiHelpers` overloads had no caller and were deleted. `NoOneReachesTheGenericRepositoryExceptThePersistenceAdaptersArchUnitTest`
keeps the end state over the whole assembly by IL.

The Epic 6507 DoD line "no production code depends on generic `IRepository<T>`" now holds, read as "outside the
repository classes, the persistence adapters and the composition root" (ADR-290).

No behaviour change for users.

## Slices

| Slice | What | Main commits |
|---|---|---|
| A1 | The Work Items module reads work items, Features and transitions by name; the shared IL rule | `0a842a7bc` (oracle), `aaf0a6c04`, `fea6a7021` |
| A2 | Refinement, write-back, connection health and the metrics and Features controllers read by name | `bb80db0e8`, `9299a0dd9` (oracle), `0004f3618`, `2b5502473` |
| A3 | Flow metrics reads snapshots, work items and Features by name | `2246d5f1f` (oracle), `3daabb34c`, `3ab27f4f5`, `caf3aad76` |
| A4 | The two demo backfill handlers read by name | `29d26422b` (oracle), `27e4ef092`, `aea1dac93` |
| A5 | The condition members are `protected`; units read by name; the source scan retires | `a56c4b29b` (oracle), `e90b1cde5`, `4400bb479`, `2d610614d` |
| A final refactor | One filtered query per read family, ordering tie-break removed, ADR-270 rows | `410044fac` to `546dab873`, `14a2553f0` |
| B1 | The four Flow metrics snapshot ports | `ebf11a004`, `d81076b9f` (oracle), `0fe8d5689` |
| B2 | The five Work Items ports | `edac5f8c3` (oracle), `db7f4a654`, `ae04daeec` |
| B3 | The Feature and Portfolio ports | `76739e12a` (oracle), `614498250`, `ab420af5d`, `a91d5da01` |
| B4 | The Delivery, delivery metric snapshot and API key ports | `4255f14a0` (oracle), `5b890496e` |
| B5 | `IRepository<T>` internal; updaters and licence guard on `IUnitReader`; the whole-assembly guard | `ed7054920` (oracle), `e9e736169`, `0a353a137` |
| B final refactor | Port docs, one member order on the fourteen ports, usings | `6e42c78d3`, `3552bc473`, `f3b3b5e0d` |

## Gates

- Oracle reviews: every slice accepted, several after one revision. B5 first proved the riskiest assumption: Moq can
  still proxy an `internal IRepository<T>` once `DynamicProxyGenAssembly2` is a friend assembly (`TeamUpdaterTest`
  33/33 on a throwaway change).
- Embedded slice reviews: all accepted, A and B. B3's review found what targeted runs missed: the port-fixture lifetime
  check, which only the full suite runs, so every slice that changes a registration ran the full suite once.
- Whole-candidate reviews: A accepted; B accepted with no findings, after the S1 to S4 oracles were re-approved at the
  shared rule files' current bytes (B5's oracle added members to them).
- EXAMINE: both features derived indeterminate on an observation gap (no admitted public probe shows emitted SQL or
  per-class results). A's E3 was waived under the maintainer's standing decision for Epic 6507; B's E3 was waived by
  the maintainer on 2026-12-05, each naming the tests that cover it.
- Full filtered backend suite: 17,776 passed before the A push (`bdfb9571f`); 17,810 passed before the B push
  (`c804dddcb`); `dotnet build` with no warnings both times.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because no page, setting or user-visible behaviour changed. |
| Screenshots | N/A, because nothing a user sees changed. |
| Demo data | N/A, because the demo data does not show persistence internals; the demo backfills and `DemoDataService` keep their behaviour, pinned by their handler tests and `DemoDataServiceTest`. |
| Website assets | N/A, because no file under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or payload changed. |
| Context map, `ARCHITECTURE.md` | Done. ADR-270: the line listing what stays outside the modules (the generic repository is internal), and every listed-edge row naming `IRepository` that a slice removed (R-P6 corrected to 16 edges into five types). `ARCHITECTURE.md` §8 states that the generic repository is internal to the persistence layer (`0a353a137`); §4 needed no edit, no context or edge changed. |
| Usage-data event | N/A, because the change is behaviour-free for users (DEVOPS). |
| Mutation | Done per slice on the backend lines each slice changed. A: A1 5/5, A2 6/6, A3 41/42 with one equivalent, A4 22/22, A5 16/16 with the pinning class in the filter, final 53/54 with one equivalent. B: B1 to B4 had nothing to mutate (interface declarations and registrations); B5 9/9. Frontend N/A, no frontend file changed. |
| Release notes | N/A; written at /release. |

## Left open

- `ForecastUpdater.StoredEntities` has no test that drives it: the forecast updater's periodic refresh throws
  `NotSupportedException`, and Stryker made no mutant for the one-liner. The Team and Portfolio updaters' versions are
  driven by their tests.
- The role-port set block is copied into four feature A oracle files (B2 oracle review, non-blocking); a shared helper
  would remove it.
- `internal` is visible to the whole assembly (one assembly, ADR-289), so who may hold `IRepository<T>` inside it is
  enforced by the architecture test, not by the compiler. Reflection, raw SQL and direct `LighthouseAppContext` use
  are outside that test.
- A Team without a connection cannot be stored (the connection id is a required foreign key); ADR-290's design rejected
  summing `TeamCountsByConnection` partly on that case, which does not occur.
- An examine probe for persistence paths would let EXAMINE observe these promises instead of a waiver.
