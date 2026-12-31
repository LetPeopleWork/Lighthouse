# Bug 7032: small display errors around parents and levels, and a wrong Blocked since

Workspace: `docs/feature/bug-7032-level-words-and-blocked-since/`. Worked directly, rigor `thorough` (Opus builds, Sonnet reviews).

## What shipped

- **Blocked since is the start of the block.** The lists, the stale marks and the stale signal at refresh took the day the item entered its
  state. They now read the start of the recorded block, on every level. On a past day it is the block that was open then.
- **One rule for the record of a block.** At every refresh an item has an open block exactly while it is blocked and not finished. An item that is
  already blocked when Lighthouse first sees it is blocked since that day, on every level.
- **Warnings in the item's own words.** "No child Changes yet for this Goal. It counts as 0." The hint about the default size stays only on the
  level that has this setting. The level of an item is the level of the unit that holds it.
- **Smaller corrections.** "1 Feature has no parent", a known parent without an address is plain text, and the metrics report says No Parent.
- **Reports.** The Blocked since column is offered on every level, and a new Daily report starts with it. Saved reports are unchanged.
- **Help text.** The stale items explain that an item blocked for long enough is stale.

## Gates

| Gate | Result |
|---|---|
| Builds | `pnpm build` and `dotnet build` clean |
| Backend tests | 21,048 passed, 0 failed, on the reviewed code |
| Frontend tests | 7,641 passed on the final code: reports, metrics, units, portfolios, features, shared components, hooks and models. Three tests in files this Bug does not touch were over the time limit under load and pass alone |
| Review | Accepted in the second round. The first found a test that compared every field of a list row, and that an item listed by units of several levels got the wrong level. The reviewer's four deliberate breaks each turned a test red |
| Mutation | Work items 92 %, Flow metrics 100 %, frontend 99 % after two new tests, see `mutation/results.md` |
| Real pages | `items-below-show` topics `nothing-below`, `held-later` and `parents`: all five points of the Bug read as decided on four levels |
| E2E | 7 of 7 on a throwaway instance: blocked items, reports, units on a third level. The one test there that reads live Azure DevOps was left out |
| CI | Watched on the push; the Bug is closed only when it is green |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D1 to D6 all followed. D1: the short warning. D2: words come from the level, never from a fixed name. D3: Blocked since is the start of the block, on every level, for lists and stale marks. D4: first seen blocked counts from that day. D5: the column in reports on every level, saved reports unchanged. D6: the help text |
| Docs prose | Done: `metrics/flow-overview.md`, `metrics/widgets.md` |
| Screenshots | N/A, because no screenshot test names a changed text, and the pictures of reports show a Team, where the columns did not change |
| Demo data | N/A, because the correction needs no new demo data |
| Website assets | N/A, because no picture changes |
| Clients (CLI, MCP) | N/A, because the clients are being retired. No route or field was removed; a Feature answers one more field, its level |
| Context map, `ARCHITECTURE.md` | No context, term, event or edge changed. ADR-068 and ADR-104 are amended, `brief.md` and `c4-diagrams.md` follow |
| Usage-data event | N/A, because a correction adds nothing to count |
| Expensive tests in the area | The row comparison of `Slice04OneListPerOwnerScenarios` moved off the host into `FeaturesListReadsTest`. `Slice04OneListPerOwnerScenarios` and `Slice02FeatureBlockedCaptureTest` stay on `HostUsersStillToMove` with their other rows, because this correction does not touch those subjects |
| Mutation | Done, see Gates |
| Release notes | N/A; written at /release |

## For the release

- Blocked since and the stale marks now count from the start of the block. Dates can be later than before, and stale marks can disappear until the
  threshold is reached again.
- An item above the Teams that was already blocked gets the day of the first refresh after the update as its start. Its date is empty until then, and
  charts and lists of earlier days show it as not blocked.
- Finished items no longer count as blocked.

## Knowingly open

- Bug 7033: Blocked since is always empty in some lists, the default size is tied to a fixed level, and a finished item still gets the warning about
  missing children above level 2.
- Story 7034: every text uses the word of the level it speaks about.
- While the levels are still loading, a warning uses the general words for a moment.
- An item whose unit just let it go has no level until the next unit refreshes; its warnings use the general words until then.
- `Feature.LevelNumber` still names the level by the first unit that lists the item, not by the unit that holds it. It feeds the reasons of the
  outlook.
