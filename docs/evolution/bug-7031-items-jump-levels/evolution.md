# Bug 7031: an item showed items of other levels

Workspace: `docs/feature/bug-7031-items-jump-levels/`. Delivered through the nwdes bugfix route in three slices, rigor `thorough` (Opus
builds, Sonnet reviews and examines).

## What shipped

- **Counts and lists.** An item above the Teams counts and lists only the items that a unit on the level directly below holds. Before, every
  item that named it as parent counted, so items that skip a level, or that no unit's query returns, showed up in Overall and in the details.
- **No fetching of parents.** Lighthouse no longer asks a tracker by key for the parents its items name. A parent is known only when a unit
  holds it, and an item that no unit holds is deleted at the next start or refresh. Every refresh of a unit above the Teams sends fewer
  requests. The server lost about 400 lines of production code.
- **An unknown parent is a link.** Where only the reference of a parent is known, it links to the item in the tracker. The address comes from
  the item's own link; in doubt the reference stays plain text.
- **Linear.** Initiatives are no longer read. A Project shows No Parent.

## Gates

| Gate | Result |
|---|---|
| Tests | Oracles: 9, 8 and 5 tests red before their slice, all green after it. Full backend suite: 21,018 passed, and the two licence tests that need an ignored file passed with it in place. Full frontend suite: 11,833 passed |
| Builds | `pnpm build` and `dotnet build` green on the final code |
| Mutation | Backend 91 % on the changed lines (21 of 23), frontend 94.7 % (36 of 38), see `mutation/results.md` |
| Whole-candidate review | Accepted in the third round. The first found a user page that still promised to keep a parent, the others only messages of the examine command |
| EXAMINE | Accepted. The ten blocking expectations are met. The advisory one, a Linear Project shows No Parent, could not be seen because a throwaway instance has no Linear; a test of the refresh with the real Linear connector and prepared answers covers it |
| E2E | 8 of 8 on a throwaway instance: units on a third level, CSV, blocked items, Overview tables. The one test there that reads live Azure DevOps was left out |
| CI | Watched on the push of this commit; the Bug is closed only when it is green |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D1 to D8 all followed. D1: only units directly below count and list. D2: items without a unit do not count, and since D6 they are not stored. D3: no hint. D4: rigor `thorough`. D5: pushed without asking again. D6: no parent is fetched by key, on any level and by any connector. D7: an unknown parent is a link wherever a known one is; the list beside the Work Distribution chart stays as it was. D8: a Linear Project names no parent |
| Docs prose | Done: `portfolios/detail.md`, `portfolios/edit.md`, `portfolios/portfolios.md`, `concepts/howlighthouseforecasts.md`, `concepts/worktrackingsystems/linear.md` |
| Screenshots | N/A, because no picture shows a parent that no unit holds, and the look of a list did not change |
| Demo data | N/A, because every parent the demo files name is in a file a unit reads or was unknown before |
| Website assets | N/A, because no picture changes |
| Clients (CLI, MCP) | N/A, because the clients are being retired. No route and no field changed; the references endpoint answers fewer parents |
| Context map, `ARCHITECTURE.md` | ADR-270 no longer lists `ParentFeatureRefresh`; ADR-139, ADR-183, ADR-285 and `brief.md` name what was removed. No context, term, event or edge changed |
| Usage-data event | N/A, because a correction adds nothing to count |
| Expensive tests in the area | None of this subject's tests started a host. Host tests of the removed parent fetch were deleted with it |
| Mutation | Done, see Gates |
| Release notes | N/A; written at /release |

## For the release

- After the update, numbers of items above the Portfolios can change, and an item whose only children skipped a level shows `0 of 0`.
- An organisation that has only Teams and Portfolios sees the ID of a Feature's parent instead of its name. To see names, add the level above
  and a unit whose query returns those items.
- Linear Projects no longer show their Initiative.
- Past daily snapshots keep the old numbers.

## Knowingly open

- An item that leaves one unit before another unit's query returns it is deleted in between, also when an item names it as parent. Its history
  starts again. Before, being named as parent kept it.
- When the links of a Feature name several issues that no unit holds and nothing says which is older, the lowest key wins.
- An item held both right above the Teams and on a higher level lists its child items first while its progress counts Work Items. Older than this
  bug.
- Not shown by the examine command, covered by tests only: an item naming a parent on its own level, start and target dates, the clean-up of an
  existing installation, and that no request asks for a parent.
- Seen by the examine command and not changed: a warning on a higher level that speaks of "this Portfolio's settings", the note "1 Features have
  no parent", a known parent without an address drawn as an empty link, an empty parent cell instead of No Parent in the metrics report, and an
  empty Blocked since right after an item got blocked.
