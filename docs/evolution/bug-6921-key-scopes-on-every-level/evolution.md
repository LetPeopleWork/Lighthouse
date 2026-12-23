# Bug 6921: System scopes and unit names of API keys

An administrator could not create an API key limited to System: the dialog kept Create disabled, because it waited for a
unit that a System scope does not have. The key list also showed a number instead of a name for every unit above the
Portfolio level.

## What was delivered

Create becomes available for a System scope once its access is chosen. Target stays visible, empty and disabled. The key
list names the unit of every scope, on every level. A unit whose name cannot be loaded keeps its number.

Each chip in the list asks only for the units of its own level, so one level that cannot be loaded does not hide the names
on the others.

Workspace: `docs/feature/bug-6921-key-scopes-on-every-level/`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Dialog and list as sketched, with no new control: followed. The unit names were added to this bug: followed. Rigor `standard`: followed. A test that a unit without a name adds no control: added. Push although the final check stayed open: decided by the maintainer on 2026-12-23. |
| Docs prose | `docs/settings/apikeys.md` already describes the System scope and the unit names. Nothing to change. |
| Screenshots | N/A, the layout is unchanged. |
| Demo data | N/A, demo data holds no API keys. |
| Website assets | N/A, no asset changed. |
| Clients (CLI, MCP) | N/A, only the web page changed. |
| Context map, `ARCHITECTURE.md` | N/A, no context or edge changed. |
| Usage-data event | N/A, a corrected dialog is not a new feature. |
| Expensive tests in the area | None touched; no backend file changed. |
| Mutation | Frontend 81.82 % (`mutation/results.md`); backend N/A, no file changed. |
| Release notes | N/A; written at /release. |

## The final check stayed open

The source-blind examination ran three times, which is all nwdes allows, and closed as undecided each time. Nothing it saw
contradicts the fix.

- Round 1 met two of four expectations. The test names did not show the other two, so they were rewritten.
- Round 2 met three. Nothing showed that no new control appears when a unit's name cannot be loaded. A test for it was added
  and approved by the independent reviewer.
- Round 3 saw no test results, because the test command was called with an option it does not know. So no round has
  confirmed that last expectation.

The code of the page has not changed since round 2. The full frontend tests passed before that last test was added, and
the browser test with a real sign-in passed as well.

## Knowingly left open

- A System row carries no unit only because choosing System clears it. The request itself does not check this again.
- No test looks at Access on a new row before a scope type is chosen.
- A server that sends no level with a scope has its units above the Teams read as Portfolios, so a unit of a higher level
  keeps its number or could show the name of a Portfolio with the same number.
