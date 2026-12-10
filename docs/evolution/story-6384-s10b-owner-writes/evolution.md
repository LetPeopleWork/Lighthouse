# Story 6384 S10 B — Work Items writes its own rows, and inner code gets the connection handed in

Delivered 2026-12-10. ADO #6384 (S10, data ownership per context), feature B. Feature A was the ownership catalogue and
its rules; feature C, which takes the navigation from a unit to its connection away, completes the Story. Workspace:
`docs/feature/story-6384-s10b-owner-writes/`.

## What was delivered

Backend only, with no migration. Everything but S5 is behaviour-free.

- **S1. Work Items writes the manual Feature order.** Set-up still decides about a move and announces it; the places
  are written behind Work Items' contract `IManualFeatureOrder`. Set-up's `Application` reaches no database context
  any more, and its list of outbound edges falls from 16 to 3.
- **S2. Work Items writes blocked spells and Feature work.** Demo data backdates blocked spells through
  `IBackdatedBlockedSpells`. `TeamRepository.Remove` is gone: the database cascade already removed a deleted Team's
  Feature work.
- **S3. Tests put a unit on its connection through one helper** (`UnitOnAConnection.StoredOn`), in 243 files, so that
  feature C changes one place.
- **S4. Inner code is handed the connection.** Application services and API helpers no longer walk from a Team or
  Portfolio to its connection; the entry point passes it in. A rule lists the four types that still read it.
- **S5. A Feature's child items show the estimate a Team inherits.** The one visible change: an item had no estimate
  when its Team takes the estimation field from the connection. Each distinct Team is read once, not once per item.

The list of writes into another context's table falls from 26 to 20. Production members that only tests still used are
removed.

## What was learnt

- Two frozen test files can clash: S4's made-up example tripped S3's rule. The test author resolved it, not the crafter.
- S5's records first claimed promises of other slices, guessed to satisfy the tool. Read the obligation's text before
  binding it.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because the docs already say what S5 makes true: a Team can follow the connection's estimation (`docs/teams/edit.md`), and the Estimate is offered where an estimation field is configured (`docs/metrics/widgets.md`). |
| Screenshots | N/A, because no screenshot shows a Feature's child items of a Team that follows the connection's estimation. |
| Demo data | N/A, because no stored shape changed, and the demo's blocked history is the same. |
| Website assets | N/A, because no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because no route or response shape changed: the `estimate` field existed and is now filled in one more case. |
| Context map, `ARCHITECTURE.md` | Done, with this commit: ADR-270's rule R-OS3 and its Feature ranking note, and ADR-291's rows for the references that move to #6785 and Epic #6455. `ARCHITECTURE.md` §8 names no counts, so it stays right. Two contracts were added inside Work Items; no context, edge or term. |
| Usage-data event | N/A, because the feature adds no user action to count. |
| Mutation | Done: 88.7 % on the changed lines, each survivor explained (`mutation/results.md`). |
| Release notes | N/A; written at /release. The maintainer wants no Release Notes tag on #6384 (2026-12-10). |

## Knowingly left open

- EXAMINE accepted the feature. E3, that each renamed test kept its meaning, carries an observation-gap waiver: no
  probe shows the suite before the rename. A real Postgres conflict during a move was not probed either.
- S3's rule does not see a connection set through `IWorkTrackingSystemOptionsOwner`. No test does that today, except
  S4's made-up example.
- The other references into another context stay listed until #6785 and Epic #6455 (maintainer, 2026-12-10).
