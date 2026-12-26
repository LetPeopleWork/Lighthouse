# Where Story 6970 stands (2026-12-26)

Runs in AFK mode. Marker: `.nwave/afk.json`.

| Slice | State |
|---|---|
| S1 open a report, creation limit | on `origin/main`, CI green (run 51780232625) |
| S2 create, edit, delete, templates | on `origin/main`, CI green (run 51920254369) |
| S3 notes | built, refactored, reviewed, mutation run done. Next: merge `origin/main`, the shorter set of R10, push |
| S4 the page of all reports, REST deprecated | not started; the text for the oracle is `.nwave/6970-s4-ad.full.md` |

After S4: refactoring, review and EXAMINE of the whole Story, mutation of what changed since, the full gates, push, hold.

## To remember

- `ReportSchema` in `models/Report.ts` is used only by `Report.test.ts` now. It goes with the last REST slice.
- The step that says who asks for a field that checks for itself (`UnitAccessCheck`) has no test yet. S4 has to bring it.
- A refactoring broke four tests outside the slice's own classes. Run the whole `Acceptance.GraphQl` folder after every change there.
- A note can vanish from the list until the next read when the list was being read during the save. It was so over REST.
- The bundle-size warning of `pnpm build` was there before this story. Mention it at the end.
- Background jobs, timers and the scratchpad do not survive a restart. Create the 15-minute heartbeat again on resuming.
