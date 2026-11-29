# Feature: story-6370-s05b-verify-func-predicate-filtering

Story #6370 · S05b Verify in-memory filtering via `Func` predicates; fix if confirmed · Epic #6507 (Narrow
persistence access: repositories by role)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-14-s05b-verify-func-predicate-filtering.md`](../epic-6264-modular-monolith/slices/slice-14-s05b-verify-func-predicate-filtering.md)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-3, D-6264-4); waves start at DESIGN.

**Maintainer, 2026-11-29:** Epic #6507 is the next improvement Epic. All its open Stories go to Next, S05b first.
Because Epic 6474 is in flight (feature A, slice 03 parked on `wip/epic-6474-feature-a-s3`) and changes the Team
and Portfolio repositories, S05b runs **measure first** and **stops before any signature change**. The maintainer
then decides: fix now (and rebase the 6474 branch onto it, with their OK) or after 6474 feature A has landed.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (dependency graph `S05a ==> S05b..S05f ==> S05g`) · How to pick up a Story · Stories → S05b,
  S05c–e, S05g · Cross-Cutting Impact Checklist · Outcome KPIs + guardrails (KPI 4, KPI 12) · Wave Decisions ·
  Risks 2, 4, **6** (S05b may change runtime cost; results must stay identical) · Improvement log (S05a: the
  `GetAllByPredicate` guard; S05f: parity classes proving reads equal on SQLite and Postgres).
- ADR-163 (repository conventions; S05g generalises it). ADR-268 (ratchet convention).
- Epic 6474 DESIGN, `docs/feature/epic-6474-one-structure/feature-delta.md` "Domain Model — Epic 6264 re-cut":
  S05c/S05d collapse into `IUnitReader`/`IUnitStore` (slice 03).
- Prior art: `IUsageDataConsentRepository` stays off `IRepository<T>` partly because `GetByPredicate` filters in
  memory (its summary says so).

## Wave: DESIGN / [REF] DoR re-run (2026-11-29)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | `GetByPredicate(Func<T,bool>)` calls `DbSet.SingleOrDefault(predicate)`; a `Func` binds to `Enumerable.SingleOrDefault`, which suggests every row is loaded. `Exists(Func)` goes through it. `FeatureRepository` overrides it with `AsEnumerable()` over its includes. |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | Real call sites in the re-count below (credentials, features, snapshots, verdicts, Team/Portfolio `Exists`). |
| 4 UAT | PASS (catalogue) | Three AC in the brief, all observable (generated SQL or row counts). |
| 5 AC from UAT | PASS | AC map to the brief's hypothesis and its "disproved if". |
| 6 Right-sized | PASS | Size S for the measurement; the fix is sized at the hold (verify first, fix second). |
| 7 Technical notes and cross-cutting | PASS | Catalogue checklist; re-answered at DESIGN. |
| 8 Dependencies | PASS | Soft: S05a #6369 Closed. Overlap: Epic 6474 slice 03 (Unit ports), handled by the measure-first stop. |
| 9 Outcome KPIs | PASS | KPI 12 (mutation) if code changes; the evidence record otherwise. |

## Wave: DESIGN / [REF] Baseline re-count (old → new, 2026-11-29)

| Measure | Brief / catalogue | Today |
|---|---|---|
| `Func` members on `IRepository<T>` | `GetByPredicate`, `Exists` | Same two (`Services/Interfaces/Repositories/IRepository.cs:16`, `:30`) |
| Implementation | — | `RepositoryBase.GetByPredicate` → `DbSet.SingleOrDefault(predicate)`; `Exists(Func)` → `GetByPredicate(...) != null`; `FeatureRepository.GetByPredicate` → `GetFeatures().AsEnumerable().SingleOrDefault(predicate)` |
| `.GetByPredicate(` call sites (production) | — | **35** in **19** files (grep) |
| `.Exists(x => …)` call sites (production) | — | ≤ **32** in ≤ 17 files (grep; includes `List<T>.Exists`, DESIGN counts the repository ones exactly) |
| Callers named after a repository variable | — | credentials 5, features 4, snapshots 2, process-behaviour snapshots 1, verdicts 1, optional features 1, `teamRepository.Exists` 1, `portfolioRepository.Exists` 1 (the rest use other variable names) |
| `GetAllByPredicate` allow-list (KPI 4, for context) | 13 (S05f) | **13** files, unchanged |
| Test files naming `GetByPredicate` or `.Exists(` | — | 197 (mostly Moq set-ups; a signature change rewrites them, which matters for the 6474 conflict) |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTO shapes, serialized responses, UI pixels and topologies unchanged. Existing API, E2E and response tests stay green unmodified, apart from tests that move along with their code. Same rows and order for every caller.
- [ ] **Ratchet in the same change**: if a fix lands, a rule stops new `Func` predicates on repositories (inline list, never loosened).
- [ ] **Moves separate from edits**.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code** (only if code changes).
- [ ] **Architecture docs in the same change**: `ARCHITECTURE.md` §8 records the finding (confirmed or refuted).
- [ ] **Payoff measured where claimed**: if confirmed and fixed, measured before and after on the restored production-like dev database.
- [ ] **No user-facing release notes** unless the maintainer says so.
- [ ] **Terminology**: names follow ADR-270's glossary.
- [ ] **Cross-cutting re-check**: RBAC, Lighthouse-Clients, Website, usage-data event, UI sketch, each answered with no silent N/A.
- [ ] **Evidence on both providers**: SQLite and Postgres (shared container, fresh database per case); EF InMemory translates nothing.
- [ ] **Stop before any signature change** and hand the fix-or-wait decision to the maintainer (Epic 6474 overlap).
- [ ] **ADR number from `origin/main`** at write time, if an ADR is added.
