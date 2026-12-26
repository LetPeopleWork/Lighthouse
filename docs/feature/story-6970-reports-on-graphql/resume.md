# Where Story 6970 stands (2026-12-26)

Runs in AFK mode. Marker: `.nwave/afk.json`.

| Slice | State |
|---|---|
| S1 open a report, creation limit | on `origin/main`, CI green (run 51780232625) |
| S2 create, edit, delete, templates | on `origin/main`, CI green (run 51920254369) |
| S3 notes | on `origin/main`, CI green |
| S4 the page of all reports, REST deprecated | built, reviewed, mutation run done. No push of its own (R13) |

`origin/main` is merged and the last refactoring is done. Left: the review of the whole Story, EXAMINE (`Scripts/examine/examine-feature report-work-show <topic>`), the full gates, the browser tests, the push, hold.

## To remember

- `ReportSchema` in `models/Report.ts` is used only by `Report.test.ts` now. It goes with the last REST slice.
- The step that says who asks for a field that checks for itself (`UnitAccessCheck`) has no test yet. S4 has to bring it.
- A refactoring broke four tests outside the slice's own classes. Run the whole `Acceptance.GraphQl` folder after every change there.
- A note can vanish from the list until the next read when the list was being read during the save. It was so over REST.
- The bundle-size warning of `pnpm build` was there before this story. Mention it at the end.
- Background jobs, timers and the scratchpad do not survive a restart. Create the 15-minute heartbeat again on resuming.
