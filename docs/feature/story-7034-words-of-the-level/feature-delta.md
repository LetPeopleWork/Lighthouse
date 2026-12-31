# Story 7034: every text uses the word of the level it speaks about

Status: DISCUSS done; its review findings are taken up. Size M. Story 7030 is merged into this Story (2026-12-31).

## Request

> Expected: each text uses the word of the level it speaks about. Where a text is about several levels, it is worded so that it holds for all of
> them. The texts are sketched and agreed before they are built.

Taken over from Story 7030:

> 1. One entry point that gives the unit word, the item word and the size word of a unit, singular and plural.
> 2. A check in the build or the tests that fails when code reads those terms directly. Files that do so today are on a list that may only shrink.
> 3. Go through the list by area: fix wrong words on upper levels first; the rest moves when a feature touches it.

## Decisions

| # | Decision | Status |
|---|---|---|
| D1 | Stories 7030 and 7034 are one Story, 7034 | Confirmed by the maintainer |
| D2 | DISCOVER and DIVERGE are skipped | Confirmed by the maintainer |
| D3 | A text about several levels lists every level in the organisation's own words: "Update All Teams, Portfolios and Strategies" | Confirmed by the maintainer |
| D4 | Backend texts a user reads are reworded so that they need no unit word ("No work items were found for this configuration."). Logs, API documentation and developer errors stay | Confirmed by the maintainer |
| D5 | The check also finds unit words typed into the code, not only direct reads of the terms | Confirmed by the maintainer |
| D6 | Texts about a tracker's own thing ("Linear Team"), the names of API key scopes, demo names and phrases such as "valuable for your team" stay | Confirmed by the maintainer |
| D7 | The texts below under "Agreed texts" are built as sketched. Wording the code forces to change follows the same style and is listed at the hold | Confirmed by the maintainer |
| D8 | While the levels load or cannot be read, texts about the two lowest levels show their words at once (the Terminology carries them); a text about a higher level leaves the unit word out, and a list says "Update All". No page waits and no wrong word shows | Confirmed by the maintainer |

Carried over from Bug 7032: nothing is tied to a Team or a Portfolio. Levels are 1, 2, ... x, each with its own words for its unit and its items.

## Inventory

Counted by search on 2026-12-31, frontend without tests: 32 files read the Team or Portfolio term, 79 read the Work Item or Feature term, 18 read
both. The texts below were read; the other files on the list were not judged one by one.

**A. About one unit: use the word of its level**

| Place | Today |
|---|---|
| Delivery dialog, tabs and release tab | "Couldn't load this Portfolio's Features.", "... tracked by this Portfolio" |
| Delivery timeline | "A Team from outside this Portfolio", `DeliveryGrid/timeline/deliveryTeamLanes.ts:267` |
| Activity list | Every upper unit is called Portfolio, `components/App/Header/TaskManager/ActivitySection.tsx:90` |
| Members of a unit | "Failed to load portfolio members.", built in `hooks/useScopedAccess.ts:50` from the Portfolio term for every upper unit |
| Limit on the page of an upper unit | "Free users can only update portfolio data for up to N portfolio." (typed in), `pages/Portfolios/Detail/UpperUnitOnItsLevel.tsx:429` |
| Upper unit not available | "This portfolio is unavailable ..." (typed in) |
| Why an item cannot be moved | "belongs to no Portfolio", "in a Portfolio you do not run" (typed in) |
| Upgrade notes, moved item | Upper unit is called Portfolio |
| Leaf unit: limit, not available, add to an upper unit | "team" typed in; "Add Team to a Portfolio" |

**B. About several levels: list every level (D3)**

| Place | Today |
|---|---|
| Update all, name and Premium hint | "Update All Teams and Portfolios"; the hint is typed in |
| Question before an update | "Update 3 Teams and 2 Portfolios?" |
| Overview without access | "... access to any teams or portfolios" (typed in) |
| Access: everyone signed in, all units | "every Team and Portfolio", `pages/Settings/Rbac/EveryoneSignedInSection.tsx:129`; "All Teams and Portfolios", `RbacSettings.tsx:255` |
| Reports: owner step, reports page, why Remove is held back | "any Team or Portfolio", `modules/reports/all/OwnerStep.tsx:40` and `:101`, "a Team's or Portfolio's Reports tab", `ReportsPage.tsx:93`; `pickLimit.ts:24` |
| Upgrade notes, double type | "Teams and Portfolios read it as before", end of the sentence in `pages/Settings/Organization/UpgradeNotesBox.tsx:93` |
| Onboarding | "Group Teams into a Portfolio for Flight Level II metrics ..." |
| Delete all data, load demo data | "teams, portfolios", "teams and projects" (typed in) |

**C. Backend texts a user can read: no unit word (D4)**

Validation results of the connectors ("... for this team configuration.", "No portfolio features were found ..."), the connection that is in use, the
limit of a report run (`ReportsController.cs:52`), the refused refinement state (`RefinementSettingsValidator.cs:77`), the limit for CSV
(`LeafUnitCollectionEndpoints.cs:125`). The connection in use is `ConnectionInUsePolicy.cs:11`.

Also in this group: the summary of the forecast filter ("Excluded 3 work items via team forecast filter", `ForecastFilterRuleService.cs:99`). It is
part of the forecast answers, so it is reworded too.

These stay, under D4: "Role is invalid for team scope." is a developer error, because the pages only send roles from a fixed list; the reasons on
`CheckedInHandler` are access notes on an action, read by the architecture tests and not by users; the message of the structure migrator is a start-up
error for the operator.

## Promises

- P1. A text about one unit names it, and its items, with the words of that unit's level, on every level.
- P2. A text about several levels holds for every level the organisation has. It never leaves one out and never names one it does not have.
- P3. With one level only, no text speaks of a level above it.
- P4. Code that reads the terms directly, or types a unit word into a text, fails the check unless its file is on the list. The list can only shrink.

## Slices (confirmed by the maintainer)

| Slice | What a user sees | Depends on | Size |
|---|---|---|---|
| S1 | The Delivery dialog and timeline of a unit on any level speak that level's words. (Inside: the one entry point and the check with its list) | none | M |
| S2 | Everything else about one unit: activity list, members, limits, not available, moving an item, upgrade notes | S1 | M |
| S3 | Texts about several levels: update all, question before an update, overview, onboarding, access, reports, delete all data and demo data | S1 | M |
| S4 | Messages from the backend read right on every level | none | S |

The other files on the list stay there and move when a feature touches them.

Existing pieces S1 builds on: `useLevelWords`, `useLevelItemWords`, `useSizeWords`, `useItemWordsOfUnit` and the types under `models/Levels`. DESIGN
decides how they become one entry point. The check starts with every file that breaks the rule on that day on its list.

## Open questions

- Question before an update: the page only knows how many Teams and Portfolios use a connection (`usedBy`), so a text per level needs counts per
  level. Owner: DESIGN.
- Activity list: does a task know the level of its unit? Owner: DESIGN.
- Does the limit for free users count per level or over all upper levels? The text must say what the code does. Owner: DESIGN.

Exploration with a model was skipped: the values are texts without order, timing or state of their own.

## DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | N/A, because no action, page or data is added; only the wording on access pages changes |
| Clients (CLI, MCP) | N/A, because the clients are being retired. To check in DESIGN if a payload changes for the counts per level |
| Website | N/A, because this corrects words and adds no capability |
| Context map | Organisation set-up owns the levels and their words; the pages of the other contexts read them. No new term, event or edge. No new surface: every text stays where it is |

## Agreed texts

Levels in the examples: Team, Portfolio, Strategy. The unit shown is a Strategy, its items are Goals. Only words change, no layout.

| Slice | Where | Text |
|---|---|---|
| S1 | Delivery dialog | Couldn't load this Strategy's Goals. |
| S1 | Release tab | Work is tagged against this Release, but none of those Goals are tracked by this Strategy. Widen what the Strategy covers to bring them in. |
| S1 | Timeline | A Team from outside this Strategy |
| S2 | Activity list | Strategy |
| S2 | Members | Failed to load strategy members. |
| S2 | Limit | Free users can only update up to 1 strategy |
| S2 | Not available | This Strategy is unavailable or you no longer have access. Contact a System Admin if you need access restored. |
| S2 | Moving an item | Goal X belongs to no Strategy, so nobody can decide where it sits. |
| S3 | Update all | Update All Teams, Portfolios and Strategies |
| S3 | Its Premium hint | Please obtain a premium license to update all teams, portfolios and strategies. |
| S3 | Question before an update | Update 3 Teams, 2 Portfolios and 1 Strategy? (levels with 0 are left out) |
| S3 | Overview, no access | You currently do not have access to any teams, portfolios or strategies. Contact a System Admin to request access. |
| S3 | Access | Everyone who can sign in, now and later, can read every Team, Portfolio and Strategy, and can vote and comment on Refinement. |
| S3 | Reports | You are not Admin of any Team, Portfolio or Strategy. |
| S3 | Onboarding, step 3 | Group Teams into a Portfolio for metrics and continuous forecasting on that level. |
| S3 | Delete all data | This will permanently delete all data including teams, portfolios, strategies, forecasts, and configuration. (rest unchanged) |
| S3 | Load demo data | Important: Loading demo data will remove all existing teams, portfolios and strategies! |
| S4 | Validation, nothing found | No items were found for this configuration. |
| S4 | Validation, error | Validation failed due to an unexpected error. |
| S4 | Connection in use | Cannot delete this connection because it is still in use. |
| S4 | Report run too large | A run is too large: pick at most 50. (the number comes from the code) |

With one level only, each text names just that level.

## AFK session (2026-12-31)

Maintainer decisions: each slice wraps up with refactor, review and mutation; each slice is pushed once its gates are green; rigor `standard` for all
slices (Sonnet designs and builds, Haiku reviews and examines); no other session goes first.
