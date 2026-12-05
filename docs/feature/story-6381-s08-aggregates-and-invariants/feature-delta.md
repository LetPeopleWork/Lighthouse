# Feature: story-6381-s08-aggregates-and-invariants

Story #6381 · S08 Aggregates and invariants · Epic #6511 (Aggregates and data ownership)

- Catalogue: [`docs/feature/epic-6264-modular-monolith/feature-delta.md`](../epic-6264-modular-monolith/feature-delta.md)
- Brief: [`slices/slice-25-s08-aggregates-and-invariants.md`](../epic-6264-modular-monolith/slices/slice-25-s08-aggregates-and-invariants.md)
- ADR: [`adr-270-bounded-contexts-context-map-and-module-layout.md`](../../product/architecture/adr-270-bounded-contexts-context-map-and-module-layout.md)
- Big Picture board this Story builds on: [`story-6357-s01-bounded-contexts-context-map/event-storming/board.md`](../story-6357-s01-bounded-contexts-context-map/event-storming/board.md)

DISCUSS: covered at Epic level (see the Epic's Wave Decisions D-6264-3, D-6264-4, D-6264-9, D-6264-15); waves start
at DESIGN.

**Maintainer, 2026-12-05:** prep for Epic 6511 starts now, in parallel with the close of Epic 6507. S08 goes first,
because S10 and S13 both depend on it (hard) and S07c depends on it (soft).

## Wave: DESIGN / [REF] Inherited

Linked, not copied. The catalogue is the single source of truth.

- Catalogue: Story Map (S08 ==> S10, S08 ==> S13, S08 --> S07c) · DDD vocabulary · How to pick up a Story ·
  Stories → S08, S07c, S10, S13 · Cross-Cutting Impact Checklist · Outcome KPIs + guardrails (KPI 12) · Wave
  Decisions (D-6264-9, -13, -14, -15, -16) · Risks 1, 2, 4, 6 · Improvement log (S01: the Big Picture board and
  ADR-270).
- ADR-270 (contexts, glossary, `Modules/<Context>/{Domain, Application, Adapters}`). ADR-290 (persistence by role).
  ADR-164 (archived-Delivery write refusal in the aggregate) and ADR-169 (remote-owned fields refuse hand mutation):
  in-repo precedents for an invariant in the aggregate.
- Epic 6474 (levels and units) changed the Feature/Portfolio model since the brief was written. The seed reads
  today's code.

## Wave: DESIGN / [REF] DoR re-run (2026-12-05)

| DoR item | Status | Evidence |
|---|---|---|
| 1 Problem statement | PASS | Invariants live in services, so any caller can skip them; the invariant inventory in `design/es-seed.md` names each one with file and line. |
| 2 Persona | PASS | `lighthouse-maintainer` plus the CI build; `@infrastructure`. |
| 3 Domain examples | PASS | The real candidate roots and rules in `design/es-seed.md`. |
| 4 UAT | PASS (catalogue) | Four AC in the catalogue, three in the brief, all checkable by review or by entity unit tests. |
| 5 AC from UAT | PASS | AC map to the Elevator Pitch "After". |
| 6 Right-sized | PASS by waiver | Size M for the catalogue step; DESIGN cuts it into slices of a day or less, one context's catalogue per slice (D-6264-4). |
| 7 Technical notes and cross-cutting | PASS | Catalogue checklist; re-answered below. |
| 8 Dependencies | PASS | Soft on S01 (Done 2026-11-01). Epic 6510 (modules) Released. No hard dependency open. |
| 9 Outcome KPIs | PASS | KPI 12 (mutation score held); the Epic DoD line "aggregate roots and their invariants are catalogued per context". |

## Wave: DESIGN / [REF] Baseline re-count

In `design/es-seed.md` §1 (old → new for every number and candidate root in the brief).

## Wave: DESIGN / [REF] Cross-cutting re-check

- RBAC: no change to authorization behaviour. Access-context aggregates (UserProfile, RbacGroupMapping, ApiKey) are
  catalogued; any invariant that moves stays behind `IRbacAdministrationService`.
- Lighthouse-Clients: N/A, because no route, DTO shape or response changes.
- Website: N/A, because nothing a user sees changes.
- Usage-data event: answered at DEVOPS (expected N/A, behaviour-free).
- UI sketches: N/A, because nothing a user sees changes.
- Terminology: names follow ADR-270's glossary and the seeded default terms.

## Wave: DESIGN / [REF] Opener — design-level Event Storming with the maintainer

D-6264-15: S08's DESIGN opens with a design-level session per context, run **together with the maintainer**, building
on S01's Big Picture board. It is never run alone.

- Seed: `design/es-seed.md` (drafted from the code; every root and boundary in it is a candidate).
- Walk: one context at a time in chat, one decision at a time.
- Publish: the agreed board as `design/board.md` (and a visual board), like S01.
- S07c's question (Team and Portfolio: a `WorkTrackingOptions` value object or the `WorkTrackingSystemOptionsOwner`
  base type) is put to the session as an open question, because the brief says its decision goes into S08's
  catalogue.

## Checklist (ticked through DELIVER)

Improvement-work rules:

- [ ] Behaviour-free: routes, DTO shapes, responses, UI pixels and topologies unchanged; existing API, E2E and
      response tests green unmodified, apart from tests that move with their code.
- [ ] Ratchet in the same change, inline file-list baselines, never loosened.
- [ ] Moves separate from edits.
- [ ] Every brief number re-counted at pick-up (above).
- [ ] Mutation last, on frozen code; the touched area's score does not drop.
- [ ] ARCHITECTURE.md and changed ADRs updated in the same change.
- [ ] No user-facing release notes.

Epic per-Story checklist:

- [ ] One context at a time.
- [ ] Terminology follows ADR-270's glossary and the seeded default terms.
- [ ] Cross-cutting re-check answered with no silent N/A (above).
- [ ] Follow-up Stories listed, each with its own Elevator Pitch and releasable alone.
- [ ] Pure calculators and policies explicitly left alone.

## Wave: DESIGN — outcome (2026-12-05)

Design-level Event Storming walked with the maintainer in eight rounds; every decision is in
`design/session-decisions.md`. The catalogue is ADR-291 (`docs/product/architecture/adr-291-aggregates-and-invariants-per-context.md`),
reviewed independently (changes requested, no blockers; all applied). New glossary rows in ADR-270; ARCHITECTURE.md §7
updated. Follow-ups #6781-#6788 created under Epic 6511. S07c #6379 decided "not adopted, superseded"; it closes with no
code once this record is pushed.

S08 delivers documents only, so it runs no nwdes feature: its DELIVER is this ADR plus its review.

## Wave: DEVOPS

- Platform risk: none (documents only).
- Usage-data event: N/A, because S08 changes nothing a user does.
