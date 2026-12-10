# Story 6384 S10 C — A unit knows its connection by id

Delivered 2026-12-10. ADO #6384 (S10, data ownership per context), feature C, which completes the Story. Feature A was
the ownership catalogue and its rules; feature B let each owner write its own rows. Workspace:
`docs/feature/story-6384-s10c-connection-by-id/`.

## What was delivered

Backend only, with no migration, and nothing a user or a client can see.

- **S1. Trackers are handed a unit on its connection.** `TeamOnItsConnection` and `PortfolioOnItsConnection` pair a
  unit with the tracker connection it is stored on, and refuse a pair that does not belong together.
- **S2. The pair answers inherited settings.** A reader that had not loaded the connection used to get "no setting"
  and no error; now the unit alone has no such answer, so the compiler stops it.
- **S3. A unit holds its connection by id.** The navigation is gone, and whoever needs the connection reads it once.
  A load of a unit no longer joins a table that another context owns.

With the Story, every table has one context that owns it, only the owner writes it, and the list of navigations into
another context's entities is two entries shorter.

## What was learnt

- A step that keeps both ways alive makes a wide change small: the pair came first and passed every question on, then
  took the answers over, and only then did the navigation go.
- The design asked for a second, untracked read of a connection being saved. Writing the test showed that no test could
  tell it from the tracked one, so it was not built.
- Stryker cannot match some test classes with hand-written test names, and then stops at once. Leave those out.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because nothing a user sees changed. |
| Screenshots | N/A, because no screen changed. |
| Demo data | N/A, because the stored shape did not change; the demo data now sets ids. |
| Website assets | N/A, because no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or response shape changed. |
| Context map, `ARCHITECTURE.md` | Done: ADR-241, ADR-270, ADR-291 and `ARCHITECTURE.md`. |
| Usage-data event | N/A, because the feature adds no user action to count. |
| Mutation | Done: 79.1 % on the changed lines, 86.7 % without mutants that only change wording (`mutation/results.md`). |
| Release notes | N/A; written at /release. The maintainer wants no Release Notes tag on #6384 (2026-12-10). |

## Knowingly left open

- Saving a unit that moves to another connection reads that connection once more, and its answer is now filled from
  the new connection; before, parts of it could come back empty.
- The other references into another context stay listed until #6785 and Epic #6455 (maintainer, 2026-12-10).
- The rows of a removed connection's units go by the database's cascade, as before.
