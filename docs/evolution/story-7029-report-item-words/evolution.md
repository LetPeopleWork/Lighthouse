# Story 7029: a report names its items with the words of its unit's own level

Workspace: `docs/feature/story-7029-report-item-words/`. Delivered through the nwdes bugfix route, one slice (rigor standard: Sonnet
builds, Haiku reviews and examines). DISCUSS, DESIGN and DEVOPS were skipped on the maintainer's word.

## What shipped

- The Then & Now report, page and PDF, names items with the word of the level its unit is on. A report of a unit above the lowest level no longer
  says Work Items.
- The size measure of the metrics report is named like the size chart, for example Features Size, in the report and in the step where it is
  chosen.
- Total Arrivals says the singular for exactly one item.
- A PDF waits until the levels are read. If they cannot be read, it says so, and Retry asks again only for what failed.

## Gates

| Gate | Result |
|---|---|
| Tests | Oracle of 8 tests, all red before the fix and green after it. Full frontend suite: 11,764 passed. Full backend suite: 20,952 passed. Report E2E: 10 of 10 passed |
| Builds | `pnpm build` and `dotnet build` green on the final code |
| Mutation | Frontend 97.2 % (35 of 36) after one added test, see `mutation/results.md` |
| Whole-candidate review | Accepted without a blocker, four notes |
| EXAMINE | Accepted, all three expectations met |
| CI | Watched on the push of this commit; the Story is closed only when it is green |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | All followed: route, rigor, the Then & Now report on page and PDF, the size measure of the metrics report, only words change |
| Host decisions, for the maintainer | The size measure is "Features Size", like the size chart, not "Feature Size". Total Arrivals has a singular. A PDF waits for the levels |
| Docs prose | Done: `docs/reports/thenandnow.md`. `docs/reports/metrics.md` already said Features Size |
| Screenshots | N/A, because the pictures show a report of a Team with the default words, which read as before |
| Demo data | N/A, because no new capability is added |
| Website assets | N/A, because no picture changes |
| Clients (CLI, MCP) | N/A, because the clients are being retired and no API changes |
| Context map, `ARCHITECTURE.md` | N/A, because no context, term, event or edge changes |
| Usage-data event | N/A, because no new capability is added |
| Expensive tests in the area | The feature listed none. The component tests it touched only had their rendering wired to the levels |
| Mutation | Done, see Gates |
| Release notes | N/A; written at /release |

## Knowingly open

- Story 7030: one place for the words of a unit and its items, and a check that nothing bypasses it. It holds the other places found, such as the
  "Work Item Types" heading in the settings of a Portfolio.
- The field `workItemsTerm` in `wizard/refusalWords.ts` and `reportRefusalCopy.ts` is never shown. It belongs with Story 7030.
- The head of a PDF can read "Team Team Zenith" when the name of the unit starts with the word of its level. Seen, not changed.
