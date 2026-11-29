# Slice 16 — S05d Role-specific persistence ports for Portfolio

> **Removed 2026-11-29 (ADO #6372): absorbed into S05c #6371** (`slice-15-s05c-team-ports.md`). Kept for its history; do not pick it up.

Epic #6264 · `@infrastructure` · job_id: infrastructure-only · **Size M**

## Goal

Replace `IRepository<Portfolio>` (~35 injections, plus the existing `IPortfolioRepository`) with intention-revealing readers and stores.

## IN

- Ports such as `IPortfolioReader.ForConnection(id)` and `IPortfolioStore.Save(portfolio)`, named per S01.
- No `IQueryable` / `Expression` / `Func` in the signatures.
- Remove the files that switch over from both S05a baselines.

## OUT

- Feature and Delivery repositories. ADR-163's archived-delivery narrowed port already exists and is the model to follow.

## Hypothesis

As in S05c. **Disproved if** consumers need ad-hoc predicates.

## Acceptance criteria

- [ ] No production consumer of `IRepository<Portfolio>` outside the composition root.
- [ ] Ports free of `IQueryable`, `Expression` and `Func`. S05a lists shrink in the same PR.
- [ ] Behaviour-free, tests green, mutation score held.

## Dependencies

- Hard: S05a; **Epic 6474 slice 03** (Unit ports), see the update below.
- Soft: S05c (same pattern), S01.

## Notes for DESIGN

Portfolio is concurrency-tokened. Keep token handling intact.

## Slicing

Carpaccio slicing into ≤ 1-day slices happens at this Story's DESIGN.

## Update 2026-11-29 — re-scoped after Epic 6474

Epic 6474 slice 03 builds `IUnitReader` / `IUnitStore`, which replace a Portfolio pair as well as a Team pair
(`docs/feature/epic-6474-one-structure/feature-delta.md`, "Domain Model — Epic 6264 re-cut"). So this Story
**waits for 6474 slice 03**. After that, it moves the remaining `IRepository<Portfolio>` consumers onto the Unit
ports and removes the `IPortfolioUpdater` facade that 6474 keeps behind a caller ratchet. The Delivery
repositories and `RecordableDeliveries` (S03d's note in the catalogue) stay out, as above. Re-count after slice 03.
