# Bug 6987: Refresh History used fixed level names

Refresh History named every unit *Team* or *Portfolio*, whatever the organisation calls its levels, and called a unit of
the third level or higher a *Portfolio* too.

## What was delivered

Each entry reads the word of the unit's own level and the unit's name, in the *Entity* list and on the bars of the
overview. Entries run from the lowest level up and by name within a level, with the forecasts last. A chosen unit's
figures, chart and sentences use its level's word for an item. The server answers every refresh with the level of its
unit, looked up when the history is read, so refreshes from before the change are right as well; nothing was migrated.

Workspace: `docs/feature/bug-6987-refresh-history-level-names/`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D1 labels and order, D2 stays on REST, D3 rigor `standard`, one mutation run at the end and push when green, D4 slow tests moved down first, D5 a chosen unit's average and chart, D6 third review round and rebase, D7 the general terms stand in when the level names cannot be read: all followed. |
| Docs prose | `docs/settings/refreshhistory.md`. |
| Screenshots | No `@screenshot` test covers this page. `docs/assets/settings/RefreshHistory.png` was taken by hand and still reads *Items* where the page now reads the level's word; see "Knowingly left open". |
| Demo data | N/A, the three-level demo scenario already shows it; the user check ran on it. |
| Website assets | N/A, no asset changed. |
| Clients (CLI, MCP) | N/A, the answer only gains a member, and the clients are to be reworked. |
| Context map, `ARCHITECTURE.md` | N/A, no new context, edge or event. The surface stays System. |
| Usage-data event | N/A, corrected names are nothing a person uses more or less. |
| Expensive tests in the area | The page's 33 rendered tests (2.9 s) became 11, with the rules proven on functions. No test on `HostUsersStillToMove` is about this page. |
| Mutation | Frontend 81.02 %, backend 90.91 % (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The screenshot of the docs page, above.
- `docs/settings/refreshhistory.md` says the page is open to everyone, but only a System Admin gets the history.
- When only the level names cannot be read, a unit above the second level carries the second level's word until a reload.
