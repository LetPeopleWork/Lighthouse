# Slice 19 — S05g End state: `GetAllByPredicate` protected; ADR-163 generalised

Epic #6264 · `@infrastructure` · job_id: infrastructure-only · **Size S** (plus remaining callers) · Pick-up group G4

## Goal

Let the compiler enforce what the S05a guard enforced, and write the narrowed-port rule down as the general rule.

## IN

- Migrate the remaining baseline callers (whatever is left after S05c–f), with the demo backfill handlers last. Possible residue: FeaturesController, TeamMetricsController, WorkItemService, OverTimeFillTarget, BlockedCountSeriesBuilder, RefreshLogService, WriteBackTriggerService, RefinementList, DemoPercentilesBackfillHandler, DemoBlockedHistoryBackfillHandler.
- Remove `GetAllByPredicate` from `IRepository<T>`. Make it `protected` on `RepositoryBase`.
- ADR-163 moves from Proposed to Accepted with a generalising note, or a new ADR.

## OUT

- Removing `IRepository<T>` for aggregates not covered by S05c–e. Record any residue as follow-ups.

## Hypothesis

Once the list is empty, protecting the method costs nothing. **Disproved if** tests rely on it. Then test builders get the named methods too.

## Acceptance criteria

- [ ] S05a `GetAllByPredicate` list empty. The guard is deleted, or kept as a belt-and-braces rule.
- [ ] Calling `GetAllByPredicate` outside a repository does not compile.
- [ ] ADR updated. New code uses intention-revealing methods (e.g. `FindDueForRefresh(today)`).

## Dependencies

- Hard: S05a–S05f, **S05h**, and the remaining callers.

## Slicing

Carpaccio slicing into ≤ 1-day slices happens at this Story's DESIGN (one caller group per slice).

## Update 2026-11-29 — extended to the end of the inheritance

The OUT line above is replaced. S05g now also takes layer 2: the role interfaces that inherit `IRepository<T>`
(`IFeatureRepository`, `IWorkItemRepository`, `IDeliveryRepository`, `IApiKeyRepository`, the four snapshot ports
and the others found at pick-up) stop extending it, so a caller of a role port no longer gets `GetAll`, `Remove` or
`GetByPredicate` for free. `IRepository<T>` is then deleted, or kept internal to the persistence adapters as the base
of `RepositoryBase`. After that, the Epic DoD line "no production code depends on generic `IRepository<T>`" holds.
Hard: S05h (the small tables) first. Size grows to M–L; DESIGN re-sizes it and may split it.

## Update 2026-12-01 — the four Forecasting readers of `IPortfolioRepository` (from S05c)

S05c (#6371) left four Forecasting files on `IPortfolioRepository`, because they use only its own named reads
(`TeamIdsOf`, `OneWithoutForecasts`, `AllIds`, `GetPortfolioIdsForTeam`), not the inherited `IRepository<T>` members.
When this Story stops `IPortfolioRepository` from extending `IRepository<T>`, decide at its DESIGN whether those reads
move to a Forecasting read port (they read the Portfolio graph for forecasting, not the unit). The maintainer chose
on 2026-12-01 to look at them here rather than in S05c. See S05c's record, OQ-2:
`docs/feature/story-6371-s05c-unit-ports/feature-delta.md`.
