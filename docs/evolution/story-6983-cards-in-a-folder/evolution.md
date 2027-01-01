# Story 6983: cards from a folder

ADO Story 6983, the last Story of Epic 6427 (Kanban as Code). Delivered 2027-01-01 in one slice, on the nwdes route in AFK mode.
The tracker stays hidden behind the server setting `Preview__KanbanAsCode` until v1 of the standard.

## What was delivered

- **A System Admin allows folders in the app**, under Settings › System › Connections. Each entry is a full path and allows everything below it.
  Adding one checks that the folder is there and can be read.
- **A connection picks an allowed folder and, if needed, a path inside it.** It has no URL, branch or token.
- **The folder is read as plain files, without git.** A change counts as soon as the file is saved. Lighthouse never writes there.
- **Every reason a folder cannot be read has its own sentence**: not allowed, not there, no right, a link, too large or too slow. In Docker the sentence
  about a missing folder says that only mounted folders can be reached. A failed refresh keeps the last data.
- **The card handling is the one of the https connection.** The same files give the same items and numbers either way.
- The tracker is now called "Kanban as Code (Folder or git)".

## Checks

| What | Result |
|---|---|
| Whole-candidate review | accepted, no findings |
| EXAMINE | accepted, 8 of 8 expectations met |
| Backend tests | 21,674, all green |
| Frontend tests | 12,066, all green |
| E2E on a throwaway instance | 3 of 3: CSV from the connection to the units, and the defaults of a connection |
| Docker, image built from the finished code | connect, refresh, a right taken away and given back, a path that exists only on the host |
| Mutation | backend 86.56 % and 83.33 % for its two modules, frontend 88 % or more in each folder |

## Found on the way

- A file that is a named pipe made the first version of the reader wait forever. The slice review found it. Files without content are no longer opened,
  and the whole read has a limit of 60 seconds on its own thread.
- The Docker check was first left out as "not possible here". It was possible, and is now part of the record (D79).

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | D61, D62, D66 to D72, D74, D76, D78 and D79 hold in what shipped; the review and EXAMINE checked them. D63 to D65 and D73 were replaced. D75: it stayed one slice. D77: followed. D33: the tracker stays hidden. |
| Docs prose | N/A until v1 of the standard (D33). For developers: ADR-309, ADR-270, `ARCHITECTURE.md`. |
| Screenshots | N/A until v1 of the standard (D33). |
| Demo data | N/A, because a hidden tracker has no place in the demo data. |
| Website assets | N/A, because no asset changes (D33). |
| Clients (CLI, MCP) | N/A, because the clients are being retired and no existing route or DTO changes. |
| Context map, `ARCHITECTURE.md` | ADR-270 has *Allowed folder* and *Card folder on disk*; `ARCHITECTURE.md` §4 names the folder. No new context, edge or event. |
| Usage-data event | N/A until v1 of the standard (D33). |
| Expensive tests in the area | None on the backend starts a host, and none was added. `CreateConnectionWizard.test.tsx` was not extended; the folder has a small file of its own. |
| Mutation | See above and `docs/feature/story-6983-cards-in-a-folder/mutation/results.md`. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- **Not tried:** Windows, macOS, Standalone and network drives. They are on the list "Not tried yet" of the Epic.
- When the named workflow file or all cards are gone, the failed refresh gives its reason only in the log, as over https.
- While a file cannot be read, a deleted card stays. The refresh history names the file, but does not say that removals wait. https does the same.
- Creating a connection through the API does not check the folder, as for every tracker. Nothing is read from a folder that is not allowed.
- A linked folder below the connected one is skipped without a word in the refresh history.
- When two System Admins change the list at the same moment, one change can be lost.
- After a subfolder is allowed itself, the edit form shows it as the allowed folder, with an empty path inside it. It is the same place.
- A name that starts with a dot, such as `.SHOP-24.md`, is read as a card. https does the same.
