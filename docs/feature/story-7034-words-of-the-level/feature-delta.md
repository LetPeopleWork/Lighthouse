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
| D8 | While the levels load or cannot be read, texts about the two lowest levels show their words at once (the Terminology carries them); a text about a higher level leaves the unit word out, and a list says "Update All". A text that needs a noun says "Unit" (added 2026-12-31). No page waits and no wrong word shows | Confirmed by the maintainer |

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
| S2 | Moving an item | Goal X belongs to no Portfolio or Strategy, so nobody can decide where it sits. (Changed by the maintainer on 2027-01-01.) |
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

## DESIGN

DESIGN ran in propose mode on 2026-12-31 with the maintainer away: each recommendation below was taken and needs no other record. D1 to D8 stand.
Items for the hold are collected under "For the hold".

### 1. One entry point for words

Pure rules in `src/models/Levels/wordsOfLevel.ts`, one thin hook `useWords()` in `src/hooks/useWords.ts` that hands them the levels read and `getTerm`.

| Rule (pure) | Answer |
|---|---|
| Unit words of a level | the level's own; levels 1 and 2 fall back to the Terminology; a higher level not read gives no words (D8) |
| Item words of a level | as `useLevelItemWords` does today, with the same D8 rule |
| Unit words of every level | plural joined with "and", singular with "or" or "and", leaf unit first; no words while the levels are not read (D8: "Update All"). One level gives just that level (P3) |
| Counted units | "3 Teams, 2 Portfolios and 1 Strategy"; levels with 0 left out |

"No words" is `undefined`, so each text has to say what it shows then. Levels 1 and 2 are safe to name from the Terminology: only the top level
can be removed and a new one gets the highest id plus one (`OrganisationStructure.cs` `RemoveLevelAbove`, `NextId`), so ids 1 and 2 are places 1
and 2, and only those two have Terminology rows (`TerminologyWords.HasRowsFor`).

The dialog gets no level today: `UpperUnitDeliveryView` does not hand it to `DeliveryModals`, and no `TerminologyOverride` wraps the Delivery view,
so S1 passes the level down to `DeliveryCreateModal`. With a higher level not read the dialog says "Couldn't load the items." (forced wording).

| Today | Becomes |
|---|---|
| `useLevelWords` | goes in S2: `useWords().unit(level)` may answer no word, and each of its 22 caller files says what it shows then (D8) |
| `useLevelItemWords` | thin adapter over the pure rules for untouched callers, which keep the Feature term while a higher level is not read; a touched caller moves to `useWords` |
| `useSizeWords`, `ItemSizeWord` | stay; part of the entry point |
| `useDeliveryItemWords` | asks `useWords`: levels 1 and 2 have their words at once and never wait (D8). It stays the loading and failure state of a Delivery on a higher level, whose columns have no word to show until the levels are read |
| `useItemWordsOfUnit` (`modules/reports/unit/wizard/itemWordsOfUnit.ts`) | stays; it only picks item words for charts |
| `levelsSentence`, `freeLimitSentence` | stay; pure sentences that take words |
| `joinedWithAnd` (`LevelsBox.tsx:56`), `joinedWithOr` (`levelReach.ts:39`) | move into one pure list helper in `models/Levels`, and both old places call it |

### 2. The check (D5)

A Vitest test, `src/unitWords.enforcement.test.ts`, with `src/unitWords.offenders.ts`. It parses each production file with `parseSync` from `vite`
(already a dev dependency), so comments and identifiers are never seen.

| Rejected | Why |
|---|---|
| Biome GritQL plugin | the only list it has is `overrides` in `biome.json`, which cannot report a stale entry, so the list would not have to shrink |
| Text search like `levelNumberPlaces.enforcement.test.ts` | cannot tell a comment, log or query key from a text |

- **Reads:** `TERMINOLOGY_KEYS.` `TEAM(S)`, `PORTFOLIO(S)`, `WORK_ITEM(S)`, `FEATURE(S)`, also by index; `getTerm("team")` and its kind.
- **Typed words:** `team(s)` or `portfolio(s)`, any case, in a string, template part or JSX text that holds a space; a single word only where a
  user reads it (JSX text, `label`, `title`, `aria-label`, `placeholder`, `headerName`, `description`, `premiumExtraInfo`, `defaultTooltip`).
- **Not looked at:** import paths, arguments of `console.*` and `new Error(...)`, test files, kits, fixtures, `src/tests`, `src/generated`.
- **Entry files, exempt:** the two new files, `ItemSizeWord.ts`, `TerminologyKeys.ts`, `TerminologyContext.tsx`, `WordsOfUnit.tsx`.
- **D6:** a short map in the test of file and exact string with its reason ("Select Linear Team", "Linear Team", "Team Admin", "Portfolio Admin",
  the splash news line, "valuable for your team" phrases). A stale line fails too.
- **Shrinking:** a listed file that no longer breaks a rule fails as stale, and the test pins the exact number of entries, so adding a name means
  raising a number a reviewer sees. Entries are files, not counts of hits, as P4 says.
- Planted-source cases in the same test prove each rule fails and each exemption passes.

**Backend texts (S4) get no guard.** A backend string cannot be told apart from a developer error or a log by form; the wording is pinned by the
tests of the refusals. The rule is D4 and the review.

### 3. Question before an update

Counts come from `usedBy`, read over GraphQL (`connectionsQuery.ts:41`, `ConnectionUsageAnswer.cs`). `upperUnits` counts every level above the
Teams (`WorkTrackingSystemConnectionUsage.cs`, `PortfolioCountsByConnection`), so today "2 Portfolios" can include Strategies.

Smallest change, additive: `ConnectionUsage` gains `levels { level unitCount }` next to `leafUnits` and `upperUnits`. No REST change
(`ConnectionUsageDto` stays), so the CLI and MCP clients are untouched. Frontend test answers that write `usedBy` need the new field: extend
`connectionFromAnswer` tests and kits first. `Lighthouse.Frontend/schema.graphql` is regenerated. While the levels are not read the title is
"Update all?" (forced wording).

### 4. Activity list

A task carries no level: `UpdateTaskResponse` (`UpdateController.cs:171`) has type, id, name, status, wait and time. `UpdateTaskNaming` already
reads the unit by id. Smallest change: an additive `int? Level` on the response, filled by the same lookup.

- A queued or running removal still has its unit, so its level resolves.
- Once the unit is gone, `Level` is null. A Team task is level 1 by its type; any other shows no unit word (D8 style). The name already falls back
  to "PortfolioDelete 4" then; that is an existing defect, listed for the hold.
- `EndToEndTests/perf` reads the list and is not affected by a new field.

### 5. The limit for free users

It counts **per level**, not over the upper levels: the level right above the Teams keeps 1 unit, any higher level keeps none
(`DefaultFreeTierLimit.Allows`, `LicenseGuardAttribute`). `useLicenseRestrictions` counts only level 2 (`usePortfoliosQuery`) and the page of every
upper level uses that answer (`UpperUnitOnItsLevel.tsx:429`).

| Level | True sentence |
|---|---|
| 1 | Free users can only update up to 3 teams |
| 2 | Free users can only update up to 1 portfolio |
| 3 and up | Free users cannot update strategies |

The agreed example "up to 1 strategy" is **not true**. The third sentence follows the backend's own refusal ("Free users cannot add or change ...").
It can only be shown if the page's Refresh button is off on levels 3 and up; today it is on and the backend answers 403. S2 includes that one
condition as a pure rule on the level. The same wrong gate and sentence on **create** (`freeLimitSentence` for level 3) and on settings save are
not in scope; for the hold.

### 6. Slow tests in the area

CI run 52936567378, artifacts `test-timings-backend` and `test-timings-frontend`; seconds are the sum per file or class.

| Slice | Slow tests whose subject changes | Plan |
|---|---|---|
| S1 | `DeliverySection.metrics` 3.5, `DeliveryCreateModal` 3.4, `.neverAGuess` 3.1, `DeliverySection` 3.1, `.loadsOnce` 2.8 | new word rules in `.test.ts`; one component test per wiring; move nothing else |
| S2 | `UpperUnitFeatureList` 3.7, `UpperUnitDetail.itemsWord` 2.6, `TaskManagerIcon` 2.7; host classes `TaskManager.Slice02SeeWhatIsRunning` 8.2, `Story6055ActivityNamesTheWork` 3.7 (both on `HostUsersStillToMove`) | level on the task is proven in `UpdateControllerTest` with mocks; no new host row; move a host row only if it is edited |
| S3 | `OverviewDashboard` 11.4, `ReportsPage` 4.9, `BulkReportWizard` 4.4, `DatabaseManagementSettings` 2.4 | sentences become pure functions in `.test.ts`; keep one render each |
| S4 | `Slice02ConnectionsSayWhoUsesThem` 2.9 (on the list), `ForecastFilterBacktest/TeamForecast` integration | only the pinned string changes; no move |
| S5 | `ConnectionAdditionalFields` 3.6 | counting rule in `.test.ts`; `levels` proven at the GraphQL port (`Acceptance/ConnectionsOverGraphQl`) |

### 7. Slices

S3 is split: the question before an update changes an API, the rest of S3 is frontend text. Five slices, each short enough for one review.
**S1 S2 S3 S4 S5**; S5 depends on S1.

| Slice | Production files | Public port and observation for the oracle | Fails before | Preparing commit |
|---|---|---|---|---|
| S1 | `wordsOfLevel.ts`, `useWords.ts`, list helper; `DeliveryCreateModal`, `DeliverySelectionContent`, `DeliverySourceTab`, `DeliveryModals`, `DeliverySection`, `UpperUnitDeliveryView`, `timeline/DeliveryTimelineTab`, `timeline/deliveryTeamLanes`, `useDeliveryItemWords`; the check and its list | the Delivery dialog and timeline of a Strategy: the three agreed texts | they say "Portfolio" | move the list helpers into `models/Levels` |
| S2 | `ActivitySection`, `UpdateSubscriptionService`, `UpdateController`, `UpdateTaskNaming` and its interface; `useScopedAccess`; `UpperUnitOnItsLevel`, `LeafUnitDetail`; `UpperUnitUnavailable` and its three callers; `FeatureMoveMenu`; `UpgradeNotesBox` (moved item); the callers of `useLevelWords` | rows, alert, tooltips and menu text on a level-3 unit; `GET /update/tasks` answers `level` | "Portfolio", "portfolio", "up to 1 portfolio", no `level` | `useLevelWords` becomes `useWords().unit`, every caller handles no word |
| S3 | `UpdateAllButton`, `OverviewDashboard`, `EveryoneSignedInSection`, `RbacSettings`, `OwnerStep`, `ReportsPage`, `pickLimit`, `OnboardingStepper`, `DatabaseManagementSettings`, `DemoDataSettings` | rendered text with three levels and with one | two levels named, or typed words | none |
| S4 | the three connectors' validation messages, `ConnectionInUsePolicy`, `ReportsController`, `RefinementSettingsValidator`, `RefinementVotesController`, `LeafUnitCollectionEndpoints`, `ForecastFilterRuleService`, `ServiceNowTeamQueryVerdict`, `ServiceNowBoardVerdict`, the ServiceNow refusal of upper units | the refusal or summary text at its port | unit word in the text | none |
| S5 | `ConnectionUsage`, `WorkTrackingSystemConnectionUsage`, `IUnitReader`, `ConnectionUsageAnswer`, `connectionsQuery`, `connectionFromAnswer`, `whatASaveAsks`, `UpdateQuestion`, `schema.graphql` | the dialog title after an Additional Field change on a connection with units on three levels | "2 Portfolios" holding a Strategy | none |

Notes per slice:

- S2, moving an item: the word is that of the item's `level`. An item no unit holds has none; the text then lists every upper
  level (corrected on 2027-01-01, see the end of this file).
- S2, moved item of the upgrade: the upgrade knew only two levels, so the word of level 2 is right; only the read moves to the entry point.
- S3, "Teams and Portfolios read it as before" (`UpgradeNotesBox`) is about the two levels a type is mapped on, not about all levels. D3 does not
  apply; it keeps the words of levels 1 and 2 (S2 file).
- S4, wording for texts with no agreed sketch: "'X' cannot be a refinement state: only To Do and Doing states can be chosen." / "... send an item
  to discussion" / "That item is not in refinement." / "Excluded 3 items via the forecast filter" / "Without a license the CSV provider allows only
  1. Use the licensed version for more."
  ServiceNow: "This team has not said ..." becomes "No work item types are named ..." / "No ServiceNow query is set ..."; "can no longer be turned
  into a team" becomes "can no longer be used"; "Portfolios are not supported for ServiceNow" becomes "ServiceNow cannot feed this level ...".
  The exact sentences are fixed by the oracle and listed at the hold.

### 8. Formal model

No checker is needed: pure functions over a short finite list, with no state, order of events or timing. Each rule is carried by unit tests:
`wordsOfLevel.test.ts` (fallback, D8, one level, lists, counts), the free-limit rule's test, `unitWords.enforcement.test.ts` (check),
`UpdateControllerTest` (level of a task).

### Open questions, answered

| Question | Answer |
|---|---|
| Question before an update | counts per level added to the GraphQL `usedBy` (point 3) |
| Activity list | no level today; additive `level` on the task (point 4) |
| Free limit | per level; levels 3 and up cannot be changed at all (point 5) |

### For the hold

1. "Free users can only update up to 1 strategy" is untrue; built as "Free users cannot update strategies", with the Refresh button off.
2. Create and settings save on levels 3 and up still use the level-2 count and, for create, a wrong sentence. Fix or not?
3. A finished removal can show "PortfolioDelete 4" in the activity list.
4. Wording forced by D8 (levels not read) and by S4, listed above, and "Update all?".
5. Slices: S3 split, S5 added. S2 is the largest (22 caller files); if one review is too much, its preparing commit is reviewed first.
6. Item words of a level 3 or higher that is not read still show the Feature term in files no slice touches.

### Not verified

No test or build ran. An item no unit holds is assumed to sit on level 2. The backend texts were found by search on single-line strings, so S4 starts by
searching the connectors and `API` again. `DeliverySelectionContent` and `DeliverySourceTab` were read by search hits only.

### Host decisions on the design (2026-12-31, for the maintainer to confirm at the hold)

- The limit per level was checked in `DefaultFreeTierLimit.Allows`: a free user keeps 3 units on level 1, 1 on level 2 and none above. S2 therefore
  says "Free users cannot update strategies" there and turns Refresh off. Nothing a free user can do today is lost, because the backend already
  refuses it.
- The five slices are accepted. The wrong gate when a unit is created or its settings are saved on level 3 and up stays out of scope.

## DEVOPS

- Platform risk: none. No new service, setting, migration, external call or pipeline change. The new check runs inside `pnpm test`, which CI runs.
- Rollback: a revert is enough. The two API additions (`level` on a task, `levels` on the use of a connection) are new optional facts, and older
  pages ignore them.
- Usage-data event: N/A, because the Story corrects words and adds nothing a user could use or leave unused.

## DELIVER

Rigor `standard` for all five slices: Sonnet writes, Haiku reviews and examines.

### Host decisions while building (for the hold)

- S1: a Delivery on level 1 or 2 no longer waits for the levels (D8; the review found it). A higher level that the levels read do not hold shows the
  could-not-load look, where it used to show the Feature word.
- S2, level 3 and up while the levels are not read: items are plain "items" ("There are no items yet.", "Refresh items"), never the Feature word.
  The limit reads "Free users cannot update at this level", members "Failed to load members.", a unit that is not available "This page is
  unavailable ...", a blocked move "This item is also worked on somewhere you do not run, ...", the create page "Create" and "Select the connection
  to use:".
- S2: an item no unit holds reads the word of level 2. It is only listed on a leaf unit's page, so it sits right above it.
- S2: the limit sentences have no full stop, as agreed; today's have one.
- S2, the same state, other texts: activity "Refreshing 'X'", report link "Name", refresh history "X", "belongs nowhere", titles "Edit", "Create" and
  "Update", "Free users cannot create at this level", "load your data", "From this level on this connection". The tab list is called "view tabs" for a
  screen reader on every level.
- S2, decided by the maintainer on 2026-12-31: where a text needs a noun (report refusals, group headings, size note, access tab, mapping and
  refresh settings, dependency warnings) it says "Unit" while a higher level is not read. Every other text leaves the unit word out, as D8 says.
- S2, open disagreement with the reviewer: `UpgradeNotesBox` and `useItemWarningTerms` read the words of level 2 from the pure rules in
  `wordsOfLevel.ts` and not through `useWords()`. The host kept it: the entry point is those rules and the hook together, and the words of level 2
  are its Terminology rows. The slice review therefore stays formally rejected; both of its visible findings (two waits for the levels) are fixed.
- The maintainer skipped the 5-minute review windows for this Story (2026-12-31).
- S3, texts about every level while the levels are not read, fixed by the host under D8 before the oracle: button and tooltip "Update All", its hint
  "Please obtain a premium license to use Update All."; overview "You currently do not have access to anything here. Contact ..."; access "...
  can read everything, and can vote and comment on Refinement." and "All Units"; reports "You are not Admin of any Unit.", "Loading your Units",
  "Your Units couldn't be loaded.", "Reports are created on a Unit's Reports tab, or here with Create reports.", "... on a Unit you are not Admin
  of."; delete all data "... all data including forecasts and configuration."; demo data "... will remove all existing data!" and "... will
  permanently delete all existing data!".
- S3: the onboarding steps name only the two lowest levels, so their words show at once. Whether the third step exists depends on the number of
  levels, so that question still waits for them; no word does.
- S4, found by the second search and added to the slice: `JiraReadException.cs` (the texts a refused Jira list shows after a refresh), three more
  ServiceNow verdicts ("this team would sync ...", "this team genuinely is the entire table"). Left as they are: "Linear team" and its wizard (D6), the
  CSV column "Owning Team" (the name of a setting), the descriptions on the Terminology page ("Plural form of 'Team'" explains that very term), access
  notes, API descriptions, logs, support details next to a verdict, and refusals only a developer can cause ("Team 5 does not exist.").
- S4, exact wording fixed by the host, all without an agreed sketch:
  Jira "..., so it cannot tell which state each item is in.", "... which type each item is.", "Nothing was changed; the items from the last refresh
  are kept.", "..., or configure a JQL query instead of a board."
  ServiceNow "No work item types are named, so nothing would be read. Enter them ...", "No ServiceNow query is set. Enter the encoded query that
  selects the records, for example ...", "Nothing of that kind would be synced, and nothing would say so.", "Until one of those changes, the sync
  would run as though that kind of work did not exist.", "... or the query genuinely selects the entire table.", "This ServiceNow board can no longer be
  used. ...", "ServiceNow cannot feed this level, and that is not planned. ServiceNow's ITSM tables carry no parent record that Lighthouse could
  forecast over: ... Rather than show you a forecast it cannot compute, Lighthouse declines. Use another work tracking system for this level."
  (the ServiceNow tables "project, portfolio and demand" keep their names).
  Other "'X' cannot be a refinement state: only To Do and Doing states can be chosen.", "That item is not in refinement.", "Excluded 3 items via the
  forecast filter" ("1 item"), "Without a license the CSV provider allows only 1. Use the licensed version for more."
- S3: the overview's limit hint says the level's own word ("Free users can only create up to 3 teams"), with the sentence the create pages share.
- S5, wording fixed by the host, without an agreed sketch: the body lists the same levels as the title: "You changed the Additional Fields. Their
  values only fill in once each Team, Portfolio and Strategy on this connection has been updated. Save only: they fill in with the next scheduled
  update instead." With one level: "once each Team on this connection". While the levels are not read: title "Update all?", body "... only fill in once
  everything on this connection has been updated. ...".
- S5: `levels` on `ConnectionUsage` holds only levels that have units on the connection, lowest first, and nothing for a connection nobody uses.
- S5, shape: `WhyUpdate` for changed fields carries `perLevel: { level: number; unitCount: number }[]` in place of the two counts, and
  `UpdateQuestion` is the place where the sentences are asked for. One row enters through the Additional Fields page, so the counts are proven from
  the GraphQL answer to the title; the sentences themselves are asked at the component, which needs no page around it.
- S2, corrected on 2027-01-01 after the examine command showed it: a Goal that no Strategy holds read "belongs to no Portfolio". Only the unit that
  holds an item says which level it is on, so without one the level is not known, and the Features page lists items of every level. The text now
  lists the upper levels (D3): "Goal X belongs to no Portfolio or Strategy, so nobody can decide where it sits." With two levels it reads "belongs to no
  Portfolio" as before, and while the levels are not read "belongs nowhere". The first agreed text "Goal X belongs to no Strategy" cannot be shown,
  because the server never sends a level for such an item. Decided by the maintainer on 2027-01-01: list the upper levels, as built.
- S4, found on 2027-01-01 after the first EXAMINE, while the examine command learned to show more refusals: saving a Strategy with a field its
  connection does not have answered "The Estimation Field is not an Additional Field of this Portfolio's connection. Nothing was saved." The search
  of S4 missed it, because the noun was filled in and not typed. The refusals of `OwnerSettingRefusals` now name no unit (D4): "... is not an
  Additional Field of the chosen connection. Nothing was saved.", with the titles "These settings name a field the connection does not have.",
  "... name parent sources that cannot be kept." and "... name a source this version of Lighthouse does not know."
- S4, left as it is: refusals that speak about a level and read its own word from the organisation, such as "Initiative is not on the Strategy level
  of Jira. Pick item types from the ones that connection lists for the Strategy level, ...". They are right on every level, but D4 read strictly
  asks for no such word at all.
- S4, corrected on 2027-01-01: "support details next to a verdict" were left as they are, but the pages show them next to a failed validation. Two
  of them named a unit: "No ServiceNow query was given, and asking the Table API without one returns the whole table." and "No work item types were
  given, and a ServiceNow read is always scoped to them." replace "The team carries ..." and "The team named ...". "Team" stays in the Linear
  details, where it is Linear's own word (D6).
- EXAMINE, second round: "FEATURES" on a Team's page was taken for a wrong item word. It is right: a Team's first tab lists the Features the Team
  works on (`docs/teams/detail.md`). The examine command names the open tab now and shows the tabs with the Team's own Work Items.
- EXAMINE, third and last round (2027-01-01): five expectations are met. E6 (no backend message shows a unit word) stays an observation gap, because
  the answers that need a real ServiceNow or another live tracker cannot be shown. **Waived by the maintainer on 2027-01-01**; the backend tests
  cover the messages they trigger.
