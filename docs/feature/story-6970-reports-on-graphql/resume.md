# Where Story 6970 stands (2026-12-25)

Held in AFK mode at the maintainer's word: the PC was shut down. Marker: `.nwave/afk.json` (`paused`).

| Slice | State |
|---|---|
| S1 open a report, creation limit | on `origin/main`, CI green (run 51780232625) |
| S2 create, edit, delete, templates | built, tests approved, code refactored, committed locally. **Not pushed**: review, mutation and full gates are still open |
| S3 notes | not started |
| S4 the page of all reports, REST deprecated | not started |

## Next steps of S2, in order

1. Slow component tests, second part: `ReportView.editWizard.test.tsx` (17 tests) and `ReportsTab.test.tsx` (47). Same rules as
   the first part; dispatch text in `.nwave/6970-s2-rf.md`, part B. `ReportsTab.createWizard.test.tsx` is done: 55 to 22 tests.
2. Adversarial review of the slice (haiku), modelled on `.nwave/6970-s1-rv.md`. Ask it to check two things on purpose:
   - the tests deleted from `ReportsTab.createWizard.test.tsx`: is each rule still proven? The host compared the names with the
     remaining tests but did not open every one. The rows 0 and -30 days were not broken on purpose;
   - the backend part of the refactoring was done without reading `backend.md`.
3. Mutation testing through `/mutation-testing` for the files of S2 (at least 80 % per stack). Helpers: `.nwave/6970-helpers/`.
4. Merge `origin/main` (the maintainer said yes for every slice of this story), then the full gates on the merged code:
   `dotnet build`, filtered `dotnet test`, `pnpm test` with `LIGHTHOUSE_TEST_WORKERS=4`, `pnpm build`, and the E2E specs
   BulkReports, Reports, ReportPdfExport and UnitOnAnyLevel through `.claude/scripts/e2e-throwaway.sh`.
5. Push, watch CI, post the slice summary. No review window. Then S3, which also takes the rest of `ReportView.test.tsx`.

## To remember

- `ReportSchema` in `models/Report.ts` is used only by `Report.test.ts` now. It goes with the last REST slice.
- Pushing S1 with the frontend time budget exceeded was allowed for that push only.
- The bundle-size warning of `pnpm build` was there before this story. Mention it at the end.
- Background jobs, timers and the scratchpad do not survive a restart. Create the 15-minute heartbeat again on resuming.
