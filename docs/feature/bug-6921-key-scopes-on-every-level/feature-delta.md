# Bug 6921: the System scope blocks Create, and the key list shows numbers for higher units

Third of a set about API keys: #6951, #6955, #6921, #6757. Each is its own nwdes feature.

## Maintainer decisions (2026-12-23)

- UI as sketched. The row in the dialog reads `[Scope type: System] [Access: System administrator] [Target: empty, disabled]`.
  Create is enabled once Access is chosen. Access is not preselected and Target is not hidden.
- The key list shows for example "Admin · Growth Strategy" instead of a number. A unit that cannot be loaded keeps the
  number. No new controls.
- The name in the key list is part of this bug.
- Rigor: `standard` (Sonnet writes, Haiku reviews).
- The bug is pushed when all gates, the review and EXAMINE pass, without asking again.

## Design note

- `isScopeRowComplete` counts a System row as complete without a unit, and the request sends `scopeId: null` for it,
  which the server already accepts.
- The list finds names with the queries the dialog already uses (`useLevels`, `useUnitsOfLevelsQuery`), keyed by level
  and unit, because units on different levels are different units.
- The dialog's query for all levels fails as a whole when one level cannot be loaded. The list must still name the units of
  the other levels, so it needs one answer per level.
- Loading and failure looks of the page stay as they are: a name that is not there yet, or cannot be loaded, shows as
  the number, as today.
- UI surface: Settings, Access, as today. Context map: Access only. No new term, no domain event, no usage-data event,
  because this repairs an existing control.
- Host-starting tests of this subject: none; the change is frontend only.
