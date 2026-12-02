# Story #6371 S05c — Teams and Portfolios are reached through two ports

Delivered 2026-12-01 to 2026-12-02 (AFK run, rigor standard; the Bug #6746 fix ran thorough), one nwdes feature with
five slices: `docs/feature/story-6371-s05c-unit-ports/`. Absorbs S05d (#6372).

## What changed

47 production files read or wrote Teams and Portfolios through `IRepository<Team>` and `IPortfolioRepository`, with
queries, conditions and writes open to every caller. Organisation set-up now publishes two ports in its `Contracts`:
`IUnitReader` (named reads only, no query or condition) and `IUnitStore` (add, update, remove by `UnitId`, save, and the
edit-path concurrency token). Every module, controller and the refresh pipeline moved onto them; the per-level
`ITeamUpdater` and `IPortfolioUpdater` interfaces are gone, and a refresh of a unit starts through `IUnitRefresh`.
`NoOneReachesTheUnitTablesExceptThePortsArchUnitTest` keeps it so over the whole assembly.

Behaviour changes, each with its own commit and test:

- Deleting a connection used by two or more Teams or Portfolios answered 500; it now answers the documented 409
  (`288329872`, maintainer answer OQ-1).
- Bug #6746: a full refresh announced a Portfolio's new delivery date twice; it now announces it once (`2924f5e2f`).
- A forecast asked for by hand now carries that with its own run, so a later automatic run does not take it over
  (`862a4b25e`, from the whole-candidate review).

## Slices

| Slice | What | Main commits |
|---|---|---|
| S1 | The two ports exist; Organisation set-up and the connection delete check use them | `46a042d48`, `288329872`, `ccac4a167` |
| S2 | Flow metrics reads units through the reader | `4002c3261`, `ebc359cf2` |
| S3 | Reports, Refinement, Promises, platform, seeding and the Delivery controllers | `99d423c94`, `3adb71ff8` |
| S4 | The Team, Portfolio, forecast, metrics and demo controllers | `96a1e1149`, `3940df529`, `45f111ccf` |
| S5 | The refresh pipeline; the updater interfaces go; the whole-assembly guard; Bug #6746 | `1e45aa3dc`, `2924f5e2f`, `2c567fbef` |

## Gates

- Oracle reviews S1 to S5 accepted; S1 to S4 oracles re-approved on their current bytes before the candidate close.
- Embedded slice reviews S1 to S5 accepted (S5 after one rework).
- Whole-candidate review: rejected once with two findings (the by-hand forecast flag; the Work Items rule's
  Organisation set-up contracts), fixed in `862a4b25e` and `57ea13aa4`, then accepted.
- EXAMINE: the first close found expectation E7 defective (it claimed a connection used by one Team still deletes,
  which contradicts the promise); E7 was replaced by E9 and the candidate re-examined. E1 to E4, E6 and E8 are
  observation gaps (no admitted probe shows which code path reads a unit, a refresh's internals, a concurrent edit or
  a live 409 body), waived by the maintainer on 2026-12-01. The re-examination on 2026-12-02 left E5 and E9 as
  observation gaps too (it took the test runs as names only); the host recorded their waivers under the maintainer's
  same decision for this Story, and the examination closed accepted.
- Full filtered backend suite: 17,177 passed on `7953d6f3e`; re-run on the rebased candidate before the push.
- Mutation, per slice, on the changed lines: S1 92.36 % (whole files), S2 3/3, S3 22/22, S4 22/22, S5 and
  Bug #6746 18/19. Survivors outside the changed lines are old logic moved unchanged (`mutation/results.md`).

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because no page, setting or user-visible behaviour changed; the 409 on a connection delete is the documented answer. |
| Screenshots | N/A, because nothing a user sees changed. |
| Demo data | N/A, because the demo data does not show persistence internals. |
| Website assets | N/A, because no file under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or payload changed; the 409 was already the documented answer. |
| Context map, `ARCHITECTURE.md` | ADR-270 unchanged: the ports realise Organisation set-up's existing ownership of the units, no new context, term or edge. `ARCHITECTURE.md` §4 (Organisation set-up row and the update code), §6 (the ports bullet, written in S5), §7 (the edit path applies the token through `IUnitStore`) and §8 (Teams and Portfolios stored behind two ports). |
| Usage-data event | N/A, because the change is behaviour-free for users (DEVOPS). |
| Mutation | Done per slice, backend; frontend N/A, no frontend file changed. |
| Release notes | N/A; written at /release. |

## Left open

- The update queue keeps only the newest parked follow-up while a forecast runs, so a later automatic request can
  replace a parked by-hand one (queue owner).
- `WorkItemService.cs:122`: the fetch-fingerprint save has no test that reads it back (mutation survivor).
- The four Forecasting files that still read Portfolios through `IPortfolioRepository` are looked at in S05g #6375.
- An examine probe for persistence paths would let EXAMINE observe E1 to E4 instead of a waiver.
