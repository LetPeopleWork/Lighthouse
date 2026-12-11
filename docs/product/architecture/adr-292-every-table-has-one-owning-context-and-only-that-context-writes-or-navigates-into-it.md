# ADR-292: Every table has one owning context, and only that context writes or navigates into it

- **Status**: **Accepted** (maintainer's DESIGN hold, 2026-12-05)
- **Date**: 2026-12-06
- **Feature**: story-6384-s10-data-ownership (Story S10 "Data ownership per context", ADO #6384, Epic #6511)
- **Deciders**: Benjamin Huser-Berta (maintainer)
- **Relates to**: [ADR-270](./adr-270-bounded-contexts-context-map-and-module-layout.md) (the contexts and the Owns column),
  [ADR-291](./adr-291-aggregates-and-invariants-per-context.md) (the aggregates), [ADR-290](./adr-290-persistence-is-reached-by-role-and-the-generic-repository-is-an-adapter-detail.md)
  (persistence by role), ADR-268 (ratchet lists compared both ways)

## Context

ADR-270 says that no context writes another context's tables, and ADR-291 names the aggregates. Nothing in the code says
which context owns which table, so the rule cannot be checked, and a later split of a context would start by guessing.
Today a few writes cross a context border, and a number of entities hold an object reference into an entity of another
context. Those references force a load across the border and hide who may change what.

## Decision

1. **Ownership is logical.** One database stays. Foreign keys and cascading deletes stay: a Report still goes with its
   unit, and deleting a unit still deletes its items. Nothing in the schema, the API or the behaviour changes.
2. **One catalogue names every owner.** `TableOwnership` (in `Lighthouse.Backend.Tests/Architecture/DataOwnership`) lists
   each mapped table once: the entity type, or the name of a join table, the owning context and the aggregate. The ten
   contexts of ADR-270 own tables; a Platform lane owns the composition-root tables that belong to no context. The
   human view is the table "Who owns each table" in ARCHITECTURE.md section 8. When the two disagree, the code is right
   and the document is fixed in the same change.
3. **A completeness test keeps the catalogue true.** It reads the entity types of the database model without opening a
   connection and fails with the table's name when a table has no owner, is claimed by two entries, or an entry names
   no table. It also fails when an entity that lives in `Modules/<C>/Domain` is owned by another context.
4. **Rule (b): only the owner writes.** A write to a table that comes from another context is an offender. Today's
   offenders are listed by name in the rule and compared both ways, so the list can only shrink.
5. **Rule (c): no navigation into another context's entity.** A navigation property whose two ends have different owners
   is an offender. Today's offenders are listed by name and compared both ways. A navigation is replaced by the other
   entity's id, which keeps the column.
6. Rules (b) and (c) land in later slices of the same Story, each with its list.

## Alternatives considered

- **A database or schema per context.** Rejected: it breaks the cascades and the single-store backup, and the product
  runs on one database.
- **Check writes at run time in the repositories.** Rejected: writes also reach the database through bulk updates,
  controllers that hold the context and raw SQL, and a run-time check would cost every save.
- **Fold the rules into ADR-291 or ADR-270.** Rejected by the maintainer: ADR-291 is about aggregates, ADR-270 about the
  map. This decision gets its own record, and ADR-270 points to it.

## Consequences

- Splitting a context later starts from a list, not from reading code.
- A new entity cannot be added without an owner: the completeness test fails and names it.
- The checks read the compiled code, so they see a call and not a raw SQL text. The rule says so in its summary.
- Moving a table to another owner is an edit of one catalogue entry and one table row.

## State when Epic 6511 ended (2026-12-11)

| List of today's exceptions | When the rule came (2026-12-06) | 2026-12-11 |
|---|---|---|
| Navigations into another context's entity | 12 | **4** |
| Writes into another context's table | 26 | **20** |
| Platform writes by design | 6 | 6 |
| Writers not yet in a module | 38 | 38 |

- The four navigations (`WorkItem.Team`, `Feature.Portfolios`, `LeafCapacity.Team`, `DefaultSizeGuess.Portfolio`) go
  with Epic 6455, which replaces Team and Portfolio.
- Of the 20 writes, 14 are connectors and the parent selection filling items they hand to Work Items; a setter on such
  an object counts as a write. Neither they nor the 38 writers outside a module have a Story yet.
