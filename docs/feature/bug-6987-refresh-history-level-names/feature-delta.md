# Bug 6987: Refresh History uses hardcoded level names

## Maintainer decisions (2026-12-26)

- D1. Entries read `<the organisation's word for the level>: <unit name>`, ordered from the lowest level up, by name
  within a level, with the forecasts last (sketch option A). The bars of the overview use the same labels and order.
- D2. The fix stays on REST. Moving Refresh History to GraphQL is Story 6962.
- D3. Rigor: `standard` (Sonnet writes, Haiku reviews). Pause before the push.

## Root cause

- `RefreshHistorySection.tsx` prints the stored kind of a refresh (`Team`, `Portfolio`) as if it were a name.
- A unit above the second level is stored with the kind `Portfolio` and the level 2 that follows from it, and the answer
  carries no level at all, so the page cannot tell the upper levels apart.

## Design

- The Work Items application service answers the history with each entry's level. It looks the level up when the
  history is read, from the unit itself (`IUnitReader.AllUnitNamesAndCutoffs`), so stored rows are right without a
  migration. A row whose unit is gone keeps the level it was stored with. Neither the controller nor the DTO decides a
  level, so the GraphQL field of Story 6962 can ask the same service.
- The answer gains one member, `level` (a number). `type` stays. Nothing is removed, so the contract does not break.
- The page derives labels, order and item words from the level number in `refreshHistoryUnits.ts`, a file without React;
  the words come from `useLevelWords` and `useLevelItemWords`. A forecast keeps the label `Forecast: <name>`.
- The figures and the finding sentences use the item words of the unit's level.
- Loading: the existing spinner, until history and level names are both answered. Failure of the history: the existing
  message. Failure of the level names only: the Terminology words those hooks already fall back to.
- Hexagonal: HTTP adapter, Work Items application service and contract change. No new port, table or external call.
- Context map: Work Items reads Organisation Setup through the contract it already uses. No new edge or event.
- Surface: stays under System. Usage data: N/A, a wording fix adds no feature to count.
- RBAC: unchanged, the endpoint stays limited to System Admins.
- Expensive tests in the area: none start a host for this subject; the three component test files stay at one render per
  wiring, and the rules of label and order are proven on the function.
