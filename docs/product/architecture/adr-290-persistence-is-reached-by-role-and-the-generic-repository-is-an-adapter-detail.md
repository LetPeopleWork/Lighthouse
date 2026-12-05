# ADR-290: Persistence is reached by role: a condition never crosses a repository's public surface, and the generic repository is an adapter detail

- **Status**: **Accepted** (2026-12-05, maintainer, at the Story #6375 finalize; Proposed at DESIGN, 2026-12-03)
- **Date**: 2026-12-03
- **Feature**: story-6375-s05g-getallbypredicate-protected (ADO Story #6375, Epic #6507)
- **Deciders**: Benjamin Huser-Berta (maintainer), Morgan (Solution Architect)
- **Relates to**: [ADR-163](./adr-163-archived-deliveries-excluded-by-narrowed-port.md) (the first instance of the idea),
  [ADR-268](./adr-268-a-ratchet-guard-lists-its-offenders-by-name-in-both-directions-and-only-ever-shrinks.md) (the ratchet that carried the migration),
  [ADR-270](./adr-270-bounded-contexts-context-map-and-module-layout.md) (module layout), [ADR-289](./adr-289-module-boundaries-stay-in-one-assembly.md) (one assembly)

## Context

`IRepository<T>` gave every caller of every table `GetAll`, `GetById`, `Add`, `Update`, `Remove`, `Save` and three members that take a
condition: `GetAllByPredicate` (a lazy `IQueryable`), `GetByPredicate` (`SingleOrDefault`) and `Exists(condition)`. Fourteen role
interfaces (`IWorkItemRepository`, `IFeatureRepository`, `IDeliveryRepository`, the four snapshot ports and others) inherit it, so a caller
of a role port gets the whole generic surface as well as the named reads the port was written for.

ADR-163 decided one case: the recorder is handed a port that cannot return an archived Delivery, instead of a global query filter. Epic 6507
applied the same idea table by table (units, small tables, connections) and held the leak with a ratchet (ADR-268). At the end of the
ratchet, 17 production files still asked a repository for a condition, 33 call sites, and the guard written first in Epic 6507 (it lists the files that
call `GetAllByPredicate`, found by searching the source text) saw only 9 of those files, because it looked for one member by text and could not see
calls through the other two.

## Decision

1. **A condition never crosses a repository's public surface.** `GetAllByPredicate`, `GetByPredicate` and `Exists(Expression)` are removed from
   `IRepository<T>` and are `protected` on `RepositoryBase<T>`. A caller that needs a filtered read gets a **named read** on the repository that owns
   the table, written in the owner's words, returning an answer (a materialised list, one entity, a flag or a count), never an `IQueryable`,
   `Expression`, `Func` or `Action`. A named read calls the protected member inside the class, so the include shape of the repository's overrides
   answers it, and a read that replaces `GetByPredicate` keeps `SingleOrDefault`.
2. **A role port declares only the members its consumers use.** It does not extend `IRepository<T>`. A consumer that only reads cannot remove;
   a member nobody uses is not declared.
3. **`IRepository<T>` is `internal`, the contract of `RepositoryBase<T>`, the persistence adapters and the composition root, and of tests
   through the existing `InternalsVisibleTo`.** It is not deleted.
4. **Enforcement and its ceiling.** The compiler enforces point 1 for every type that does not derive from `RepositoryBase<T>`. Point 2 and the
   holders of `IRepository<T>` in point 3 are enforced by architecture tests (a reflection rule on the role ports; an assembly-wide IL scan for any
   `T` with an empty list outside `Program`, the repository classes and `Modules.<m>.Adapters.Persistence`). Because the modules share one assembly
   (ADR-289) `internal` is visible to every production type, so point 3 is a tested law, not a compile error; this is the same limit ADR-163 recorded
   for `RecordableDeliveries`. Reflection, raw SQL and direct `LighthouseAppContext` use are outside this decision.

## Alternatives considered

- **Only a generalising note on ADR-163.** Rejected: ADR-163's decision (the archived-Delivery marker type) is specific, and its Context and
  Consequences would carry a second, different decision. ADR-163 stays as the first instance and moves to Accepted with a pointer here.
- **Delete `IRepository<T>`.** Rejected: 141, 103 and 45 test files seed through `IRepository<Team>`, `<Portfolio>` and `<Feature>`; re-routing them
  through the context changes the tracked state they seed with and buys no consumer a narrower surface.
- **A specification, a query object or an `Expression` parameter per capability.** Rejected: a renamed predicate that brings the condition back to
  the public surface.
- **Plain adapters over `LighthouseAppContext` for every table** (the choice for tables whose repository was deleted). Rejected as the general rule:
  it copies each repository's include shape and leaves two owners of it.
- **Keep the ratchet lists forever.** Rejected: a list is a convention; `protected` is a compile error.
- **A new `ITeamRepository` for the unit adapter.** Rejected: an interface with one caller.

## Consequences

- **Positive**: new code can only use intention-revealing reads; a read-only caller cannot write; the Epic 6507 DoD line "no production code
  depends on generic `IRepository<T>`" holds as "outside the repository classes, the persistence adapters and the composition root".
- **Positive**: the text-search half of that first guard (the list of files that call `GetAllByPredicate`) retires; the compiler replaces it.
- **Negative**: named reads multiply on the repositories (about a dozen); each needs an adapter test with an independent oracle.
- **Negative**: Moq cannot proxy an `internal` interface without `InternalsVisibleTo DynamicProxyGenAssembly2`; one csproj line. It was
  untested at design time and was proved before the last slice was built: with the interface `internal` and that line added, the
  mocks of `IRepository<T>` still pass, so the fallback (keep the interface public, the architecture test as the only law) was not needed.
- **Negative**: hundreds of test files were expected to need re-wiring by the compiler; in the end about thirty did (outside the architecture tests), because tests reach
  the internal interface through `InternalsVisibleTo`.
- **Reuse verdict**: `RepositoryBase<T>` and the repositories **EXTEND** (named reads, `protected`); the role ports **EXTEND** (declare members);
  `IRepository<T>` **EXTEND** (narrow, then `internal`); `IUnitReader` **EXTEND** (two count members, a consumer's need); no new component.
- Cross-refs: ADR-163, ADR-268, ADR-270 (module lists that name `IRepository`1` shrink), ADR-289.
