# Epic 6474 feature D — Connection mapping, copy mapping, units pick their types, set-up shows the levels

DISCUSS and the shared DESIGN live in `docs/feature/epic-6474-one-structure/` (slices 08, 08b, 09, 11). The sketches
were agreed in the slice walk-throughs of 2026-11-27 and 2026-12-02 (that workspace's `feature-delta.md`, "Slice
walk-through at the start of DELIVER" and "Feature D walk-through and AFK options"), which override the slice files'
own text. This file holds what feature D's DELIVER needs on top.

## Slices

| nwdes | DISCUSS slice | ADO | Delivers |
|---|---|---|---|
| S1 | 08 | 6490 | Organization gets a "Connection mapping" tab: per connection and level, type chips with Add and Remove, the warning for a type on both levels |
| S2 | 08b | 6708 | "Copy mapping from…" takes another connection's types per level, after a preview |
| S3 | 09 | 6491 | A Team or Portfolio ticks its types from what its connection maps to its level |
| S4 | 11 | 6493 | The first-run set-up names the two levels and offers Teams only |

Slice 14 (Story 6496, the clients) is not in this nwdes feature: its code lives in the `lighthouse-clients`
repository, and nwdes refuses paths outside the checkout. It runs after S4, before the hold.

**Maintainer, 2026-12-02: slice 14 shrinks to the bare minimum**, because the MCP may move into the backend (served
over HTTP instead of stdio) and Epic 6455 changes the unit API next. No new commands (`levels list` and `connections
mapping` are dropped). The CLI and MCP only have to show the server's refusal and exit non-zero for the new 400s and
the 409 (an unmapped type, the structure words in `PUT /terminology`, a Portfolio create while level 2 is removed);
check first, fix only where they do not. The breaking change is announced in Lighthouse's release notes; a client
release only if client code changed. If nothing needs fixing, it needs no nwdes feature of its own.

## Maintainer decisions

- 2026-11-27: the sketches of 08, 09 and 11 as recorded in the walk-through; M4 kept (no Add in unit forms); renaming
  levels stays Premium; the first-run Teams-only choice belongs to 11; Copy mapping is its own slice 08b.
- 2026-12-02, after DESIGN: the five recommendations listed under "Decisions taken in AFK mode" (sub-tab name, Add
  type copy, failed-save copy, the create-defaults exception, Teams-only choice for System Admins) are confirmed.
- 2026-12-02, after S1 shipped: every Connection mapping sub-tab is named after the connection's **Name**, as on
  System → Connections. This replaces "named by its address" (the host for connections with a `url` option): two
  connections to the same Jira site, the write-back case, would otherwise get the same tab name. A small fix on S1.
- 2026-12-02: 08b is a button above the level rows with a preview dialog; only a connection of the same tracker kind
  can be the source; the copy replaces the target's mapping. AFK options: refactor, review and mutation per slice;
  push per slice with CI watched; rebase before a push allowed; after the final gates, D's finalize checklist (no
  docs prose or screenshots), then hold.

## Decisions taken in AFK mode (worth a look)

- Slice 14 runs as its own nwdes feature in `lighthouse-clients` (see Slices).
- Copy and gates the walk-through did not cover, taken from DESIGN's recommendations: a connection without an
  address (CSV, or any connector without a URL) names its sub-tab after the connection, a URL connection after its
  host; the Add type dialog reads "Needs a name" for an empty name and "{type} is already on this level." for a
  duplicate, with Add disabled; a failed or changed-meanwhile add or removal reads "Could not save. Try again." in the
  open dialog, which reloads the units; the first-run Teams-only choice shows only to System Admins, because removing
  a level is System Admin only.
- A level still on its create defaults (no admin has edited it) keeps taking the types a unit names through the API,
  as since feature A; once a System Admin edits that level's mapping, unit saves naming a type it does not list get
  the 400. Recommended by DESIGN so API-created units on a fresh connection keep working; the forms never add types.
- The both-levels line ends "Each {Team}'s and {Portfolio}'s query decides which {type} items it reads." ("...which
  Story items it reads."), not "{type}s": Lighthouse cannot form an English plural from a tracker's type name (it gave
  "Storys"). Asked at 10:35 with this as the default; no reply by 10:50.
- Expectation rows are append-only, so E1 still says "named by its address". E21 holds the amended wording;
  EXAMINE is expected to find E1 an expectation defect for its naming part.
- **S3 holes, AFK defaults (2026-12-02, revisit at the end):** found by the S3 acceptance designer, settled with the
  default the agreed slice 09 sketch points to.
  1. The three connection-change cases apply wherever a unit's connection can change: the create wizard and the
     Team and Portfolio settings.
  2. Every type the connection maps to the level is a checkbox that can be ticked and unticked. "No Add" (M4) means
     no type outside the mapping; it does not stop ticking a mapped one.
  3. A connection change names each dropped type in one line, worded after the agreed Load-from-board sentence:
     "Bug is not mapped on this connection, so it was unticked. A System Admin can add it in Organization."
  4. Kept types compare ignoring case and take the level's spelling, as Load from board does.
  5. Load from board replaces the ticks with the board types the level lists; a type ticked before but not on the
     board is unticked, as Load from board works today.
  6. A connector that uses no item types shows its line ("Item types are not used by Linear") in the form where the
     type field would be, instead of hiding the field without a word.
  7. That line names the connection's tracker kind, which the form knows from the connection.
  8. The warning on a type on both levels carries an accessible name: the S1 sentence "{type} is on both levels".
  9. Settings save as they type; with no type ticked on a typed connector they do not save and show
     "Pick at least one type." The wizard keeps Next disabled.
- S2's copy runs in one transaction by design; no test injects a failure halfway, because a fault-injection suite
  needs an infrastructure grant the project does not give per feature. Stated limit, from the S2 oracle review.
- DESIGN landed ADR-274 as `docs/product/architecture/ADR-012.md` (nwdes's file name, as feature C's ADR-010 and
  ADR-011). The mapping change reuses `ConnectionFetchShapeChanged` (Work Items refreshes the narrowed units) instead
  of a new `ConnectionItemTypesChanged`.

## Rigor profile

`thorough` for S1 (08) and S3 (09): crafter, acceptance designer and architect on opus; reviewers and examiner on
sonnet. `standard` for S2 (08b) and S4 (11): crafter and acceptance designer on sonnet, reviewers on haiku. The
shared DESIGN runs on opus (it serves S1 and S3); the whole-candidate review and EXAMINE run on sonnet, the higher of
the two reviewer models.

## DEVOPS

Platform risk: none beyond expand-only migrations, if the mapping or the set-up needs one. No new workflow.

Usage data:

- S1 (08), adding or removing a mapped type: N/A, because DEVOPS of 2026-11-02 rejected `LevelItemTypesChanged`: no
  outcome KPI needs it, and OUT-2 ("pick types instead of typing") is judged in a walk-through.
- S2 (08b), copying a mapping: N/A, because no outcome KPI counts copies; the case (a second connection to the same
  tracker for write-backs) is rare by design.
- S3 (09), a unit ticking its types: N/A, same reason as S1.
- S4 (11), choosing Teams only in the set-up: removing level 2 emits the existing `LevelRemoved` (35); no new event.

## Context map

Touches Organisation set-up (each connection's mapping: add, remove, copy; the units' type subsets; the set-up
reading the levels) and Tracker integration only through the existing board read for "Load from board". UI surfaces
(ADR-271): Organization → Connection mapping (new tab, a sub-tab per connection), the Team and Portfolio settings and
wizards, the Overview's first-run set-up. The architect names the events (at least the mapping change and who reacts,
for example Work Items refreshing the affected units). ADR-270 and `ARCHITECTURE.md` §4 are updated at finalize.

## Follow-up ideas (not in this feature)

- Maintainer, 2026-12-02: most installations have exactly one connection. A small later improvement could show each
  level's mapped types in the Levels box on Structure & terms, with a quick link to the connection's mapping tab.
  Built as agreed for now (a separate Connection mapping tab).
  Maintainer, later the same day: this becomes a read-only summary per level (types and default settings, from the
  first connection; more than one connection still to decide), handled in Epic 6349 and noted there, together with
  "Copy mapping from…" also copying the connection settings 6349 moves.
- Maintainer, 2026-12-02: read the available item types from the connection itself (ask the tracker), so Add offers a
  list instead of free text. Noted on Epic 6349, possibly a dedicated later Epic.
