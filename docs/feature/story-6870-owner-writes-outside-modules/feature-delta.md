# Story 6870: move the writers outside a module into the context that owns the table

ADO Story #6870, tagged Continuous Improvement, no parent Epic. It follows up on Epic #6511, which left these writers open
(`docs/evolution/epic-6511-aggregates-and-data-ownership/evolution.md`, "Left open").

## Maintainer decisions

| # | Decision | Date |
|---|---|---|
| M1 | DISCUSS is skipped; the waves start at DESIGN. The Story gives before, after and the behaviour-free limit, and ADR-292 holds the rule. | 2026-12-23 |
| M2 | `ApiKeyOwnerReconciliationSeeder -> ApiKey` is out of scope for now, because Story 6757 (find API keys by ID) is being worked on in `main`. The other 29 lines go ahead. Look at this line again once 6757 is in. | 2026-12-23 |

## Inherited [REF]

- ADR-292: every table has one owning context, and only that context writes it. The rule (b) list is what this Story shrinks.
- ADR-291: the aggregates and their rules. ADR-290: persistence is reached by role.
- ADR-270: the contexts, the context map, the glossary and the module layout.
- The rule: `Lighthouse.Backend.Tests/Architecture/DataOwnership/OnlyTheOwnerWritesItsTablesArchUnitTest.cs`; the lists:
  `WritesIntoAnotherContextsTable.cs`; the owners: `TableOwnership.cs`.

## Ready to start

| Question | Answer |
|---|---|
| Problem and outcome clear | Yes: the list `WritersNotYetInAModule` shrinks to nothing, or to entries kept on purpose with a reason. |
| Dependencies met | Yes: Epics #6511 and #6455 are finished. |
| Behaviour-free | Yes: routes, answers and stored data stay the same. |
| Slices | To be settled at DESIGN. |

## Baseline re-count (2026-12-23, commit b1728b954)

| List | Story / ADR-292 (2026-12-11) | Today |
|---|---|---|
| Writers not yet in a module | 38 | **30** |
| Writes into another context's table | 20 | **17** |
| Platform writes by design | 6 | **5** |

The Story covers the first list only. Units on levels (Epic #6455) is released, so there is nothing left to wait for.

## Checklist

- [ ] Behaviour-free: existing API, E2E and response tests green, unmodified apart from tests that move with their code
- [ ] Ratchet: each slice deletes its lines from `WritersNotYetInAModule`; no other list grows; no rule is loosened
- [ ] Moves and edits in separate commits
- [ ] Baseline re-counted (above)
- [ ] Mutation last, on frozen code; the touched area's score does not drop
- [ ] `ARCHITECTURE.md`, ADR-292's state table and ADR-270 updated with the code
- [ ] Host-starting test classes of the area listed, each moved down or with a reason to stay
- [ ] No release notes
