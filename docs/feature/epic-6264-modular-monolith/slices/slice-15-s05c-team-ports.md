# Slice 15 — S05c Move the remaining Team and Portfolio repository callers onto the Unit ports

> **Retitled 2026-11-29; absorbs S05d (slice 16).** The body below is the original Team-only brief. The update blocks at the end are the current scope and win where they disagree with it.

Epic #6264 · `@infrastructure` · job_id: infrastructure-only · **Size M**

## Goal

Replace `IRepository<Team>` (~37 injections) with intention-revealing readers and stores, and keep EF semantics in the adapter.

## IN

- Ports such as `ITeamReader.ForConnection(id)` and `ITeamStore.Save(team)`. Final names come from the S01 glossary and naming conventions.
- No `IQueryable` / `Expression` / `Func` in the port signatures.
- Remove the files that switch over from both S05a baselines, e.g. ConnectionSaveService and WorkTrackingSystemConnectionUsage (Team half), plus the controllers that injected `IRepository<Team>`.

## OUT

- Portfolio (S05d), Connection (S05e).

## Hypothesis

A handful of named queries cover every Team consumer. **Disproved if** consumers need ad-hoc predicates. That signals a missing read model, which is recorded for S12.

## Acceptance criteria

- [ ] `grep -rn "IRepository<Team>"` finds no production consumer outside the composition root.
- [ ] Ports carry no `IQueryable`, `Expression` or `Func`.
- [ ] S05a lists shrink in the same PR.
- [ ] Behaviour-free, tests green, mutation score held.

## Dependencies

- Hard: S05a; **Epic 6474 slice 03** (Unit ports), see the update below.
- Soft: S01, S07c (Team aggregate shape).

## Notes for DESIGN

- Team is a concurrency-tokened aggregate (ARCHITECTURE.md §7). Stores must keep the token handling and `SaveWithRetry` scoping intact.
- Team ids collide with Feature ids, so never key a cache by bare id.

## Slicing

Carpaccio slicing into ≤ 1-day slices happens at this Story's DESIGN (e.g. one consumer group per slice).

## Update 2026-11-29 — re-scoped after Epic 6474

Epic 6474 slice 03 builds `IUnitReader` / `IUnitStore`, one reader and store for every unit, Team included
(`docs/feature/epic-6474-one-structure/feature-delta.md`, "Domain Model — Epic 6264 re-cut"). A Team pair built
before it would only be merged into the Unit pair. So this Story **waits for 6474 slice 03** and then does what
6474 leaves: it moves the remaining `IRepository<Team>` consumers onto the Unit ports and removes the
`ITeamUpdater` facade that 6474 keeps behind a caller ratchet. Its baseline is re-counted against the code after
slice 03. S05b's finding (in-memory filtering through `Func` predicates) decides whether the Unit ports are
checked for it too.

## Update 2026-11-29 — absorbs S05d

With Epic 6474, Team and Portfolio are units, and a caller no longer picks between them; the Unit ports dispatch to
the level's table. One Story now does both halves: the remaining `IRepository<Team>` **and** `IRepository<Portfolio>`
consumers move onto `IUnitReader` / `IUnitStore`, and both `ITeamUpdater` and `IPortfolioUpdater` go. From S05d:
Portfolio is concurrency-tokened, so keep its token handling intact; the Delivery repositories and
`RecordableDeliveries` stay out (Deliveries are not units). The acceptance criteria above apply to both types. Size
is re-estimated at pick-up, against the code as 6474 feature A leaves it.
