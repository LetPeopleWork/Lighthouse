# Epic 6474 feature D — connection mapping, copy a mapping, units pick from it, the set-up names the levels

Delivered 2026-12-02. Feature D of four of Epic 6474 "One structure": DISCUSS slices 08, 08b, 09, 11 and 14, ADO Stories
6490, 6708, 6491, 6493 and 6496. Workspace: `docs/feature/epic-6474-d-connection-mapping/` (nwdes feature
`epic-6474-d-connection-mapping`, slices S1 to S4; slice 14 ran in `lighthouse-clients`). Product authority:
`docs/feature/epic-6474-one-structure/feature-delta.md`.

## What was delivered

Which item types count as Work Items and Features is decided once per connection, and every unit picks from that.

- **S1, slice 08 (Story 6490): the Connection mapping tab.** Organization has a new "Connection mapping" tab for System
  Admins, with one sub-tab per connection, named after the connection's Name (the maintainer amended the promise on
  2026-12-02). Each level shows its item types; a System Admin adds a type, or removes one after a dialog that names the
  units that stop reading it. A type on both levels carries a warning. Every write checks the mapping's version and
  answers 409 when it changed meanwhile. A removal that narrows units publishes the existing `ConnectionFetchShapeChanged`,
  so Work Items refreshes exactly those units.
- **S2, slice 08b (Story 6708): copy a mapping.** "Copy mapping from…" copies another connection's mapping of the same
  tracker kind, after a preview of what changes and which units stop reading a type. The copy is all or nothing, and a
  refused copy reads a fresh preview before it tries again.
- **S3, slice 09 (Story 6491): a unit picks its types from the mapping.** The Team and Portfolio settings and wizards
  show the level's types on the unit's connection as checkboxes, with no add control. A type the level does not list
  is refused with 400. Settings wait for a new connection's mapping before they save; the wizard picks the only
  connection by itself.
- **S4, slice 11 (Story 6493): the first-run set-up names the levels.** The Overview's set-up says how the levels fit
  together in the organisation's words ("Squads work on Tasks, which roll up into Features of Portfolios."), with a
  "Rename in Organization" link for Premium System Admins. While no Portfolio exists it asks whether Teams are grouped
  into Portfolios; "Teams only" removes level 2 and drops the Portfolio step.
- **Slice 14 (Story 6496), in `lighthouse-clients` (`5e9ee93`):** the CLI shows the server's reason for a refusal
  instead of "Request failed with status 400", and a "Level removed" 409 is no longer reported as a concurrency
  conflict. The MCP sends none of these requests. Not released: it goes out with the next full release.
- **After the feature, at the maintainer's request:** the Team and Portfolio save blocker reads "Pick at least one {Work Item} Type"
  instead of "Add at least one … Type", since the field has no Add control any more.

## Commits

Code and test commits by slice. The run records (`chore: record …`), the design documents and the mutation records are
in the same range and are not listed. Commits by other work on `main` in the same range are not feature D's.

| Slice | Commits |
|---|---|
| S1 | `8e5872292` stubs, `df6d104ac`, `bdbb26ab4` oracle, `3df38cebd` feature, `8d3ee0140`, `ab891ea95`, `518178929`, `5d4ca3822`, `6727bb088`, `7c4167e5c` refactors, `766501a45`, `7ce5cb60e` tests, `b1c08f914` oracle, `0007a6815` fix (sub-tab named after the connection) |
| S2 | `32532fe41` stubs, `99d039d9c`, `773023fe3` oracle, `eac1c89a1` test, `4c6736349` feature, `33fab81e7`, `22c829d67` refactors, `1a9a75ee5` test, `23b693f5e` fix, `f2a792800` mutation tests |
| S3 | `fb2e6ad04` refactor, `8c9ddae09` stubs, `e57b40901`, `979250f82`, `6f1b2d8d0`, `69a3c3635` oracle, `fabf42741` feature, `b86971ed7` test, `ecaa43bb5` fix, `f4016f391`, `4bcbe2514`, `01930e6ec`, `56e567317` refactors, `3f9b1b2fb` mutation tests |
| S4 | `aedb121a4` stub, `0104798cb`, `7bc3e988f` oracle, `3f5fdd70d` feature, `7f7148d5a` test, `12cdea0b7` refactor, `a94ec040e` fix, `491a596bb` mutation tests |
| Whole feature | `924bc042b`, `e58b762c7`, `946c5d7ba` refactors, `c8084ac06`, `e1821cfc4` evidence tests, the save-blocker wording |
| Records | whole-candidate review `e991cec56`, EXAMINE `2e2c6e921` (first), `81b3dd1a4` (E1 retired), `8675dadb2` (accepted), final mutation run `ab82b4d27` |

## Gates

- **Slice reviews:** every slice's oracle review, slice review and mutation run passed. S3's first oracle review
  rejected the oracle as not falsifiable in places; it was fixed and approved (`6f1b2d8d0`).
- **Whole-candidate review:** accepted (`e991cec56`), eight low findings, none blocking (see "Left open").
- **EXAMINE:** accepted on the third examination (`8675dadb2`). The first found E1 stale (it still named the sub-tabs by
  their address); it was retired and E22 keeps its other parts. The second found two evidence gaps, closed by the tests
  `c8084ac06` and `e1821cfc4`. The third found no test of cancelling the type-removal dialog (E3); the maintainer
  waived it on 2026-12-02 without a new test.
- **Local gates before the last push:** backend 17,679 passed, 0 failed; frontend 10,795 tests, two load timeouts in
  files feature D does not touch, both green alone.
- **CI:** GitHub Actions had an outage on 2026-12-02. The runs for S3, S4 and the final refactor each stopped in the
  Version job ("never appeared in the run listing"), so nothing was built; the maintainer chose to wait for the next
  push's run rather than re-run them.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Deferred by the maintainer (2026-12-02, AFK options) to the Epic 6474 wrap-up, as for feature C. |
| Screenshots | Deferred by the maintainer (2026-12-02, AFK options) to the Epic 6474 wrap-up, as for feature C. |
| Demo data | N/A: the demo connections' mappings are made by the start-up upgrade from the demo units' types, so the new tab shows them without new demo records; the set-up sentence reads the seeded levels. `DemoDataFactoryTest` needs no change. |
| Website assets | N/A for the whole of Epic 6474 (maintainer, 2026-12-01); no image under `docs/assets` changed. |
| Clients (CLI, MCP) | Done in slice 14: `lighthouse-clients` `5e9ee93` (pushed 2026-12-02) shows the server's refusal and stops calling a non-race 409 a conflict; a patch changeset for `lighthouse-client` is in place. Release: with the next full release (maintainer, 2026-12-02). |
| Context map, `ARCHITECTURE.md` | Done in this commit: ADR-270's Organisation set-up row and its "Connection mapping" glossary entry, and `ARCHITECTURE.md` §4, describe the mapping tab, the copy, the version check and the reuse of `ConnectionFetchShapeChanged`. No new event, so the events table is unchanged. |
| Usage-data event | N/A, as DEVOPS decided: no outcome KPI counts mapping changes, copies or ticked types. S4's "Teams only" reports the existing `LevelRemoved` (35). |
| Mutation | Done per slice, each stack at or above 80 % (`mutation/results-S1.md` to `results-S4.md`, `results-final.md`): S1 backend 94.47 %, frontend 90.07 %; S2 backend 96.13 %, frontend 84.62 %; S3 frontend 81.91 % (no backend change); S4 frontend 88.54 % (no backend change); final refactor backend 98.51 % (whole file), frontend 100 %. |
| Release notes | N/A; written at /release. |

## Decisions taken in AFK mode, worth a look

- Sub-tabs are named after the connection's Name, also for a connection with an address (maintainer, 2026-12-02).
- The nine S3 defaults in `feature-delta.md` ("S3 holes, AFK defaults").
- "Yes, Teams and Portfolios" saves nothing, so the set-up asks again after a reload until a Portfolio exists
  (maintainer: fine).
- A copy changes the source connection's version stamp, so an edit of the source during a copy is refused as "changed
  meanwhile" (maintainer: fair).
- EXAMINE's E3 gap (cancelling the removal dialog) was waived without a test (maintainer).
- The CI runs that stopped in Version were not re-run (maintainer).

## Left open (follow-ups)

- Accepted by the maintainer as they are (2026-12-02), not ticketed: a ticked type the level no longer lists is
  invisible in the form; switching connections
  A→B→A in the create wizard can apply the mapping twice; three or more levels drop one from the set-up sentence.
- Smaller review notes, not ticketed: an empty mapping version answers 409, not 400; no test pins when the settings'
  "not mapped" line clears; no fault-injection test of the all-or-nothing copy (a stated limit); copying equal lists onto
  a level that still has its create defaults answers "already the same" and keeps the defaults as their origin.
- Epic 6349 notes (added 2026-12-02): "Copy mapping from…" should also copy the connection settings 6349 moves; a
  read-only per-level summary on Structure & terms; reading the available item types from the connection.
- The Version job fails whenever GitHub's run listing lags; a follow-up could make it depend less on that listing.
