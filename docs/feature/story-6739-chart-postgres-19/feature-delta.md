# Story 6739 — Chart: move the bundled Postgres from 18 to 19, and keep all Postgres pins in one Renovate PR

The product, design and acceptance facts live in `handoff.json` (rendered as `brief.md`, `architecture.md`,
`acceptance.md`). This file holds the Lighthouse-specific maintainer decisions the nwdes record does not carry.

## Waves

- DISCOVER, DIVERGE: skipped by the maintainer in as many words (2026-12-01).
- DISCUSS: closed accepted 2026-12-01. End-of-DISCUSS checklist: RBAC N/A (no new action, page or data);
  Lighthouse-Clients N/A (no API route or DTO change); website N/A (no marketing line); context map unchanged
  (no bounded context, term, domain event or UI surface; ADR-270 and ARCHITECTURE.md §4 unchanged).
- DESIGN: closed accepted 2026-12-01. No ADR change (ADR-213 is not tied to a major). No formal model needed.
  `/continuous-improvement before` N/A: a Story without a parent Epic. Loading/failure look N/A: no new view.
- DEVOPS: closed 2026-12-01. Platform risk is covered by DESIGN (reused upgrade mechanism, all five kind
  harness groups re-run, new backup/restore harness, `ci_chart.yml` stays optional and the host runs the
  harness locally before the push). Usage data: **N/A**, because the Story adds nothing a user starts in
  Lighthouse; the bundled database's major is infrastructure, not feature use.

## Maintainer decisions — start of DELIVER (2026-12-01)

- UI sketch review: N/A, no slice changes anything a user sees in the app.
- Rigor profile: S1 `thorough` (opus crafter/designer, sonnet reviewers), because it moves customer data
  across a major; S2 and S3 `standard` (sonnet crafter/designer, haiku reviewers). EXAMINE uses the reviewer
  model of the strictest slice (sonnet).
- AFK run: slice wrap-up = refactor + review (mutation once at the end; expected N/A for lack of mutable
  production code, recorded with the reason); push = never, the maintainer pushes at the hold.

## DELIVER outcome (2026-12-01)

- S1 chart 18 -> 19: helm unittest 93/93, helm lint clean, all five kind upgrade-path groups (43 + the two
  corrected scenarios re-run green alone). S2 one-tag Renovate pins: host Renovate check observed=5, strict
  validator clean. S3 backup/restore across 18 -> 19: observed=2 with a content fingerprint; a restore-skipped
  falsifier fails.
- Slice reviews: S1 accepted, S2 accepted after one round (L2 narrowed to one tag + one branch, because a local
  Renovate run sees no release time; docs line on 17.2 volumes confirmed by a container test). Whole-candidate
  review accepted, no findings.
- EXAMINE: E1 met, E2 met, E3 unmet as an observation gap (no Renovate in the examiner's sandbox); waived by
  the maintainer with the host S2 Renovate run as coverage.
- Open for the maintainer: S3 row "older app image pinned on the 19 chart" stays NotTested (the kubernetes.md
  line warns about it).

## Finalize checklist (2026-12-01)

- Docs prose: done in the feature - docs/Installation/kubernetes.md (majors, backup line), configuration.md
  (compose example on 19, what happens to an 18 or 17.2 volume).
- Screenshots: N/A, no UI changed.
- Demo data: N/A, no data shape changed.
- Website assets: N/A, nothing the website hot-links changed.
- Lighthouse-Clients: N/A, no API route or DTO changed.
- Context map / ARCHITECTURE.md: unchanged - no context, term, event or surface added.
- Usage data: N/A (DEVOPS), no event.
- Mutation testing: N/A - no C# or TypeScript production code changed (only a Testcontainers image string in a
  test fixture); the oracles are shell/Helm harnesses outside Stryker's reach.
- Chart version: left to /release (Chart.yaml history comment names 0.1.27).
