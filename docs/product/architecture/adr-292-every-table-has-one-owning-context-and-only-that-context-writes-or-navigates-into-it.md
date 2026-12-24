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
   - **Which context a writer belongs to** (Story 6870, 2026-12-24). A type in `Models` counts as part of the context that
     `KernelCatalogue` gives it, so an aggregate there may write its own table and is named when it writes another
     context's. A `Models` type without an owner stays on the list of writers not yet in a module. A nested type counts as
     part of the context that its outermost type lives in.
   - **Four writers outside a module stay on purpose.** `DeliveriesController -> Delivery`: the controller builds a new
     Delivery from the request, adds it and saves it. A module may not know the request, so a service in Promises would
     only pass the two calls on. `PortfolioExtensions -> Portfolio`, `PortfolioExtensions -> Unit` and
     `TeamExtensions -> Unit`: they copy the saved settings from the request onto the unit, and a move would need a second
     settings type with the same fields and a second copy step. Look at them again when a second way to create a Delivery
     or to save unit settings appears.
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

## State of the lists

| List of today's exceptions | When the rule came (2026-12-06) | Epic 6511 ended (2026-12-11) | Before Story 6870 (2026-12-23) | Story 6870, feature A (2026-12-24) | Story 6870, delivery notes (2026-12-24) | Story 6870, connection settings (2026-12-24) | Story 6870, embed tokens and start-up setting (2026-12-24) |
|---|---|---|---|---|---|---|---|
| Navigations into another context's entity | 12 | 4 | 6 | 6 | 6 | 6 | **6** |
| Writes into another context's table | 26 | 20 | 17 | 17 | 17 | 17 | **17** |
| Platform writes by design | 6 | 6 | 5 | 5 | 5 | 5 | **5** |
| Writers not yet in a module | 38 | 38 | 30 | 10 | 9 | 6 | **4** |

- The six navigations are `WorkItem.Team`, `Feature.UpperUnits` (before Epic 6455 `Feature.Portfolios`),
  `LeafCapacity.Team`, `DefaultSizeGuess.Portfolio`, `UnitRefinementSettingsRecord.Team` and
  `WorkTrackingSystemConnection.DefaultsByLevel`.
- Of the 17 writes, 13 are connectors and the parent selection filling items they hand to Work Items; a setter on such
  an object counts as a write. They have no Story yet.
- Of the 26 lines that left the last list, 19 went with feature A and one with the delivery notes, which Promises now
  writes itself. Three went with the connection settings: a connection merges its own name, sign-in method and options
  (`WorkTrackingSystemConnection.ChangeSettings`), and Tracker integration builds the demo connection
  (`IWorkTrackingSystemFactory.CreateDemoConnection`). The API key seeder moved into Access before them.
  The last two went when Access's embed token repository and its "everyone signed in" seeder moved into the module.
- The 4 writers not yet in a module all stay on purpose (decision 4).
