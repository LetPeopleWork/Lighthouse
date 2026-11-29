# Feature: story-6735-s05h-small-table-ports

Story #6735 · S05h Role-specific ports for the remaining small tables · Epic #6507 (Narrow persistence access:
repositories by role)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-53-s05h-small-table-ports.md`](../epic-6264-modular-monolith/slices/slice-53-s05h-small-table-ports.md)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-3, D-6264-4); waves start at DESIGN.

**Maintainer, 2026-11-29:** S05h was added to #6507 the same day and picked up at once, because most of it has no
overlap with Epic 6474, which runs in parallel. The groups 6474 touches (API keys and user profiles, refresh log,
terminology) go last.

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (dependency graph: `S05a ==> S05h ==> S05g`, `S05b --> S05h` soft) · How to pick up a Story ·
  Stories → S05h, S05b, S05c, S05e, S05g (extended 2026-11-29) · Cross-Cutting Impact Checklist · Outcome KPIs +
  guardrails (KPI 4, KPI 5, KPI 12) · Wave Decisions · Risks 2, 4, 5 · Improvement log (S05a: the repository guard and
  `InlineBaseline`; S05f: named reads on owner repositories, parity classes on SQLite and Postgres; S02: module rules,
  `RepositoryRecognition`).
- ADR-270 (contexts, module layout `Modules/<Context>/{Domain, Application, Adapters}`, the glossary). ADR-163
  (repository conventions). ADR-268 (ratchet convention: inline file lists, never loosened).
- S05b #6370 DESIGN (`docs/feature/story-6370-s05b-verify-func-predicate-filtering/feature-delta.md`): `GetByPredicate`
  and `Exists(Func)` read the whole table; evidence E1–E12.

## Wave: DESIGN / [REF] DoR re-run (2026-11-29)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | About 20 caller files inject the generic `IRepository<X>` for 12 small tables; 18 of their lookups go through `GetByPredicate(Func)`, which reads the whole table (S05b E1, E2). |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | The real callers in the re-count below. |
| 4 UAT | PASS (catalogue) | Four AC in the catalogue, five in the brief, all CI-observable. |
| 5 AC from UAT | PASS | AC map to the Elevator Pitch "After". |
| 6 Right-sized | PASS by waiver | Size M–L; DESIGN cuts it into slices of a day or less (D-6264-4), possibly two nwdes features. |
| 7 Technical notes and cross-cutting | PASS | Catalogue checklist; re-answered at DESIGN. |
| 8 Dependencies | PASS | Hard: S05a #6369 Closed. Soft: S05b #6370 (parked; not needed first). Overlap: Epic 6474 slice 3 and feature C for three groups, which go last. |
| 9 Outcome KPIs | PASS | KPI 5 (API types on repositories: `OptionalFeaturesController` and `WorkTrackingSystemConnectionsController` are among the callers), KPI 12 (mutation), the new ratchet list. |

## Wave: DESIGN / [REF] Baseline re-count (2026-11-29, new Story, so no old numbers)

| Measure | Today |
|---|---|
| `IRepository<X>` mentions for the 12 tables (production, incl. `Program.cs`) | OptionalFeature 8, OAuthCredential 8, RecurringBlackoutRule 5, Feature 5, BlackoutPeriod 3, UserProfile 3, TerminologyEntry 2, RefreshLog 2, LicenseInformation 2, AppSetting 2, ApiKeyPermission 2 |
| Caller files (outside `Program.cs`) | See the brief's table; about 20 files |
| `GetByPredicate(Func)` sites on these tables | 18 (AppSetting 7, OptionalFeature 5, OAuthCredential 5, TerminologyEntry 1), from S05b E7 |
| 6474 overlap on local `main` (unpushed) | `ApiKeyService` (via `ApiKeyServiceCreatesAllOrNothingTest`), `TeamDeletedRefreshLogCleanupHandler`; none for the other groups |

## Wave: DESIGN / [REF] Checklist (ticked through DELIVER)

- [ ] **Behaviour-free**: routes, DTO shapes, serialized responses, UI pixels and topologies unchanged. Existing API, E2E and response tests stay green unmodified, apart from tests that move along with their code.
- [ ] **Ratchet in the same change**: an inline list of the files that still inject `IRepository<X>` for the 12 tables; it only shrinks, to empty by the end.
- [ ] **Moves separate from edits**.
- [x] **Re-count before designing**: done above.
- [ ] **Mutation last, on frozen code**: no touched file below its baseline.
- [ ] **Architecture docs in the same change**: `ARCHITECTURE.md` (§4 module map where ports land, §8 persistence) and ADR-163 if its rule changes; in the finalize checklist.
- [ ] **Payoff measured where claimed**: N/A unless DESIGN claims one (the 18 whole-table reads are on small tables).
- [ ] **No user-facing release notes** unless the maintainer says so.
- [ ] **One context at a time**: one context or table group per slice.
- [ ] **Terminology**: names follow ADR-270's glossary.
- [ ] **Cross-cutting re-check**: RBAC, Lighthouse-Clients, Website, usage-data event, UI sketch, each answered with no silent N/A.
- [ ] **New filtering reads proven on SQLite and Postgres** (EF InMemory translates nothing).
- [ ] **Module rules hold**: ports in `Application`, EF implementations in `Adapters/Persistence`.
- [ ] **6474-overlapping groups last** and re-checked against `origin/main` before their slice starts.
- [ ] **ADR number from `origin/main`** at write time, if an ADR is added.
