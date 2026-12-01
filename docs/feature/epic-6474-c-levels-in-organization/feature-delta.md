# Epic 6474 feature C — levels in Organization, the upgrade notice, rename a level, Teams only

DISCUSS and the shared DESIGN live in `docs/feature/epic-6474-one-structure/` (slices 05, 05b, 06, 15). The sketches
were agreed in the slice walk-through of 2026-11-27 (that workspace's `feature-delta.md`, "Slice walk-through at the
start of DELIVER"), which overrides the slice files' own text. This file holds what feature C's DELIVER needs on top.

## Slices

| nwdes | DISCUSS slice | ADO | Delivers |
|---|---|---|---|
| S1 | 05 | 6487 | Organization's "Terminology" tab becomes "Structure & terms" and opens with a read-only Levels box |
| S2 | 05b | 6503 | System Admins see an "After the upgrade" box: units that need a type, types on both levels |
| S3 | 06 | 6488 | A Premium System Admin renames a level's unit and item; the Terminology list drops the structure terms |
| S4 | 15 | 6497 | A System Admin removes an empty level 2 (Teams only) and can add it back |

## Maintainer decisions

- 2026-11-27: the sketches of 05, 05b, 06 and 15 as recorded in the walk-through; renaming stays Premium; Teams only
  is removing the empty level 2, not a switch.
- 2026-12-01 (entry of the AFK run): no new walk-through, build as agreed. A level 2 added back after removal gets the
  **seeded names** (Portfolio, Portfolios, Feature, Features). Wrap-up per slice: refactor, review, mutation; push per
  slice and watch CI; rebase before a push is allowed when trunk moved.

## Decisions taken in AFK mode (worth a look)

- The per-level Data Freshness values stay on Refresh & ordering in this feature. Feature B planned to move them to
  "each level's page"; the Levels box is read-only apart from Rename and Remove and no level page exists yet, so they
  move with Epic 6476 or 6455.
- Copy the sketches did not cover, from DESIGN: the Levels box reads "Your organization has one level." after level 2
  is removed; a failed dismiss, remove or add back reads "Could not save. Try again."
- `PUT /terminology` refusing the eight structure keys and the 409 on a Portfolio create while level 2 is removed
  break the clients until slice 14 (feature D) ships. Accepted, because nothing is released before the whole Epic.
- The ADR keeps nwdes's file name `docs/product/architecture/ADR-010.md`, as feature B's ADR-005 and ADR-006 did.

## Rigor profile

`thorough` for all four slices: crafter, acceptance designer and architect on opus; reviewers and examiner on sonnet.

## DEVOPS

Platform risk: none beyond expand-only migrations (whatever S2 needs to remember a dismissed line, whatever S4 needs
to record that level 2 is removed). No new workflow.

Usage data:

- `LevelRenamed`, name-only, emitted by S3 on a saved rename. Takes the next free integer in `UsageDataEventName` when
  S3 is built (34 today). Outcome: admins name their structure (OUT-3).
- `LevelRemoved`, name-only, emitted by S4 when level 2 is removed. Next free integer after `LevelRenamed`. Outcome:
  installs that run with Teams only.
- Adding level 2 back: N/A, because it only reverses a removal and no outcome KPI reads it.
- S1 and S2: N/A, because they only show information; no outcome KPI counts a visit.

Each emitting slice also lists its event in `docs/settings/usagedata.md`.

## Context map

Touches Organisation set-up (levels: read, rename, remove, add back; the upgrade notes) and its UI surface
Organization → Structure & terms (ADR-271). Units, Access and Licensing are read. The architect names the events (at
least `LevelRenamed`, `LevelRemoved`) and who reacts. ADR-270 and `ARCHITECTURE.md` §4 are updated at finalize.
- Maintainer, 2026-12-01: a unit whose connection no longer exists reads "{unit} reads no {work item} types and is not
  refreshed until one is ticked." (no brackets); a type line for a connection that no longer exists is not shown.
- Maintainer, 2026-12-01: docs prose and screenshots for feature C wait for the Epic 6474 wrap-up (or the release before
  it), in case a later Epic changes the same screens; the rest of the finalize checklist runs for C before D starts.
- Maintainer, 2026-12-01: website N/A for the whole of Epic 6474; the next website story is n-level hierarchies, which
  comes with the next Epic.
- AFK (S4, from DESIGN): the disabled Remove shows its reason in a tooltip, as the Premium Edit does; the confirmation
  buttons read "Remove" and "Cancel"; refusals carry their sentence in `detail` (for example "Delete the 2 Portfolios
  first to remove this level.").
- Host record (S4 slice review, finding 3): the S4 craft changed seven tests outside its oracle. The constructor, count
  and membership edits (LevelAdministrationServiceTest, OrganisationStructureQueryTest,
  OrganisationStructureMigrationPlanTest, AccessHttpAdaptersLayoutArchUnitTest, ContextContractsMembership) are forced by
  the new signatures. `OrganisationStructureTest`'s "one level is refused" became "a level above without the level where
  the work is done is refused", because S4's promise makes a Teams-only structure valid. `TwoLevelsFromTerminologyTest`
  expects the real unit counts (5 and 2) because S4 reports them; the acceptance designer made that change. All three are
  accepted by the host as owned by S4.
