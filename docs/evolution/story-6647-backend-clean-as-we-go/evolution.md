# Story 6647 — Clean as we go: the slowest backend host tests move down

Delivered 2026-11-28. ADO #6647 (Continuous Improvement, unparented). The Story stays open as the home for further
clean-as-we-go items; this record covers what was done under it on 2026-11-28.
Workspace: `docs/feature/story-6647-a-fetch-fingerprint/`, plus step 6 of
`docs/feature/story-6537-t10-backend-rules-at-unit-level/feature-delta.md`.

## What was delivered

1. **T10 step 6 (pushed earlier the same day, `37487de70`, `44ac8a907`).** The Integration tier median went from
   1,926.3 s to 1,601.5 s (−16.9 %) over the five earliest eligible runs. The ceilings were not lowered, because the
   spread (h = 1.45) is above the 1.25 that ADR-237 allows. The allowlist was tightened.
2. **Item B: the architecture tests share one read of each assembly (`1c0518bf8`).** `IlDependencies.ReadModule`
   now returns one module per assembly, read in full on one thread and disposed before any fixture sees it, with
   one locking resolver. No call site changed. When run alone, the Architecture namespace's testhost peak went from
   11.2 GB (still rising when stopped) and 13.2 GB (earlier full run) to **3.9 GB**. 2,488 tests passed, in 6 min 50 s.
3. **Item A: `FasterUpdates.Slice05FetchFingerprintTest` went from 47 host rows to 7.** Behaviour-free: no
   production file changed. The class keeps the refresh skeleton, the four purge-or-keep rows of the save path and
   two new seam rows. The seam rows send every fetch-shaping setting through the real PUT, one owner per field, and
   check that the stored owner's fingerprint moved.

| Slice | What moved | Now proven by |
|---|---|---|
| S1 | The full-or-delta decision and its reason (host rows 2 and 11) | `WorkItemServiceFetchDecisionTest` (6), `RefreshRoundSummaryLineReasonTest` (2), kept skeleton row |
| S2 | The 18 settings-edit cases (rows 3 and 4) | two seam rows, `FetchFingerprintTest` registered-property rows, S1 rows |
| S3 | 22 rows: state mapping and column moves, connection fields, re-saves, "changes nothing", owner independence | `FetchFingerprintTest` (+16), `RefreshLogKeepsTheSyncModeTest` (2), existing summary-line rows |

## Gates

- Each slice: oracle RED observed before craft (only the host rows leaving showed EXTRA), then GREEN. Oracles:
  S1 8/8, S2 2/2, S3 18/18.
- Deliberate breaks: 18 (S1), 36 (S2), 30 (S3). Each turns its named rows red, and the production `git diff` is clean
  afterwards. Every assertion of every removed row is mapped in `evidence/s<N>-id-table.md`.
- Reviews (haiku): the S1 and S3 oracles were rejected once each and accepted after a fix. The S1 slice review was
  rejected once and then accepted; the S2 and S3 slices were accepted. The whole-candidate review was rejected for
  two old nWave tags on the touched fixture (removed in `cc45fd80e`), and was then accepted.
- Item B review (haiku): two blockers about Cecil's lazy reads, both refuted by a probe. After the dispose, a
  member-by-member digest equals a fresh open read for both assemblies, parallel walks agree, and 607,090
  `Resolve()` calls do not throw.
- `dotnet build` 0 warnings; Test-Fast 12,536 passed.
- EXAMINE: see "Knowingly left open".

## Knowingly left open

- **The CI timing of the class (E2)** is judged after the push. The allowlist entry (91 s) stays until five plain CI
  runs show its largest time × 2.1 at or under 34 s.
- **The first EXAMINE** recorded E1 and E4 as met and E3 and E5 as observation gaps, with no contradiction observed.
  The diff it took against `main` was the stale worktree base; it runs again on the rebased tree before the push.
- Non-blocking review notes: the S3 id table could name `FetchShapingPropertyGuardTest` for the keep-history rule after
  a state-mapping edit; `acceptance.md`'s S1 text says every removed row maps to `WorkItemServiceFetchDecisionTest`,
  while two map to `RefreshRoundSummaryLineReasonTest`. Both are oracle text, frozen by their approvals.
- The same epic and slice categories remain on the Slice01 to Slice04 FasterUpdates classes and a few others; remove
  them when those classes are next touched.
- `systemd-run` is not on lean-ctx's shell allowlist, so subagents ran their filtered tests uncapped with
  `LIGHTHOUSE_TEST_WORKERS=3`.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because nothing a user sees changed; only tests. |
| Screenshots | N/A, because no pixel changed. |
| Demo data | N/A, because no feature or data shape changed. |
| Website assets | N/A, because nothing under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no API route or DTO changed. |
| Context map, `ARCHITECTURE.md` | N/A, because no context, edge or concept changed. |
| Usage-data event | N/A, because the work is behaviour-free and adds no user action. |
| Mutation | N/A, because no production code changed (item A and item B change tests only). |
| Release notes | N/A; written at /release (behaviour-free, nothing a user sees). |
