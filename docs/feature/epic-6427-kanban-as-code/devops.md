# DEVOPS: Kanban as Code for Lighthouse

Epic #6427. Status: proposed, 2026-12-24. Nothing new is deployed: no service, no server, no database change.

## CI

| Repo | What runs | When |
|---|---|---|
| `lighthouse-backlog` (private) | the checker, taken from `kanban-as-code` at a fixed commit, over all three levels | every push. Cards go straight to `main`, so a red run reports a broken card and does not stop it. Stopping is the job of the pre-commit hook, which runs the same checker. |
| `kanban-as-code` (public) | the tests of the tools; new, today it only publishes the site | every push and pull request. No secrets, and no access to ADO. |
| Lighthouse | the existing pipeline. The git tests read a repository they create themselves, never the network. | as today |

The backfill runs by hand on the maintainer's machine with their own ADO sign-in. No CI job gets an ADO or git token.

## Packaging (F2)

| Risk | Check |
|---|---|
| None from git since F2-S5: the reader is our own .NET code, without native files (D50, ADR-303) | CI runs its tests on Windows, macOS and Linux |
| `NOTICE` still names the git library of F2-S1 | its paragraph goes with the library in F2-S5 |

## Running it

| Situation | What the user has | Who acts |
|---|---|---|
| Git host down, token expired, repository moved | the last good data; the refresh is shown as failed, with the reason | whoever manages the connection |
| Lighthouse restarts | the first read downloads the cards again; the cards kept in memory are gone | nobody |
| Memory | at most about 450 MB in the worst case, two downloads at once and all kept reads full; a few MB for a normal card repository | nobody |

Going back to an older Lighthouse version: it does not know the new tracker, so the connection has to be removed first. The
release notes of that version say so.

## Usage data

**No event while the tracker is hidden (D33).** Nothing is sent for a Kanban as Code connection, and
`docs/settings/usagedata.md` does not name it. When it goes public, "A work tracking system was connected" covers it: add
`KanbanAsCode` as the next number to `UsageDataWorkTrackingSystem` and its frontend twin, and "Kanban as Code" to that line
in the docs. The way it is reached, the address and the workflow are not sent.

F1, F3 and F4: N/A, because they are outside the app.
