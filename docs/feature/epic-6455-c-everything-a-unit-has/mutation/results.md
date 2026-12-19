# Mutation testing — slice S1 (metrics of an upper unit on any level)

Run 2026-12-18 against `main` @ `30e91dddd` (plus the two kill tests below). Gate is 80 % on each stack.

## Backend (Stryker.NET)

Configs: `stryker.S1.backend.json` (first run), `stryker.S1.kill.backend.json` (kill round, narrowed to the two files with S1-owned survivors).
Filter: unit and in-process port test classes by name; `UpperUnitMetricsOnAnyLevelTest` is included (in-process harness, no host). `perTest` coverage. Wall clock 9 m 47 s (first run), 2 m 36 s (kill round).

| view | score | tested | killed | survived | no coverage |
| --- | --- | --- | --- | --- | --- |
| First run, raw, 18 whole files | 62.03 % | 553 | 410 | 143 | (in survived) |
| First run, S1 scope (see below) | 90.6 % | 297 | 269 | 28 | |
| After the kill round, S1 scope | 92.6 % | 297 | 275 | 22 | |

The raw number is buried by two big files whose S1 change is a few lines (Stryker.NET mutates whole files):
`UpperUnitMetricsService.cs` (743 lines, 35 changed; mostly a rename; real change: item sizes read through `ItemSizes` in the
feature-size chart, lines 99-150, 529-531, 548-550) scored 27 %, and `PortfolioMetricsController.cs` (624 lines, one real change at
line 279, the rest the field rename) scored 55 %. Their untouched code is covered by host-based integration suites that the filter leaves out.
S1 scope = all other files whole, plus the S1-changed lines of these two (controller line 280: killed). Files not mutated because S1 only
renamed them: PercentileFamilies, WithinSleFamilies, WithinSleInfoQuery, UpperUnitBlockedHistory, IUpperUnitMetricsService, the Blackout/Demo
handlers, PortfolioReportMetricSeries, DefaultFeatureSize, WorkItemsModule, DemoDataService, Program, UpperUnitUpdater; FlowMetricsModule (DI line).

Per file, first run (killed incl. timeout / killed+survived+no coverage): 4 snapshot models 8/8; StoredUnitKind 13/15; OverTimeHistoryFiller 83/95
(S1 changed 3 lines; survivors are at untouched lines); ItemSizes 6/7; OverTimeFillTarget 8/8; PercentileSnapshotWriter 30/31;
ProcessBehaviorSnapshotWriter 27/27; WithinSleSnapshotWriter 21/24; the four recording handlers 13/13, 15/15, 15/15, 9/10;
UnitItemsRefreshed handler 9/10 (after the kill round 10/10).

### Closed by this pass
- `UpperUnitMetricsServiceTests.GetFeatureSizeProcessBehaviourChart_SizedItemsOnly_InClosedOrderThenById_BaselineAndDisplay`: baseline and display items
  in closed-date order with the id as tie-break, zero-size items left out; killed the 4 ordering and 2 `sizes[f] > 0` baseline survivors (lines 103, 104, 109).
- `UnitItemsRefreshedMetricsInvalidationHandlerTest.HandleAsync_ItemsWithoutAParent_AreNotLookedUpAsParents`: killed the `reference.Length >= 0` survivor (line 49).
Both tests were seen failing against the mutants in the kill-round run, which now reports no survivor on those lines.

### Accepted survivors
- UpperUnitMetricsService 123, 139: message strings of the feature-size chart; wording is not the behaviour.
- UpperUnitMetricsService 531 (`s > 0` to `s >= 0`) survived only in the narrowed kill run, where the class that kills it is not in the filter; the full run killed it.
- ItemSizes 46: `parentIds.Count == 0 ? empty : ChildrenOf(...)`; mutating to always call `ChildrenOf` with an empty list returns the same empty answer; equivalent.
- StoredUnitKind 52 (`ignoreCase: false` to true) and 42 (exception text): the level names are fixed spellings; equivalent / message text. Line 52 is outside the S1 diff.
- OverTimeHistoryFiller (12), WithinSleSnapshotWriter 22/32/62, WithinSleRecordingHandler 44, PercentileSnapshotWriter 112: lines S1 did not change (log texts, channel options, pass time limit, early returns); pre-existing, reported not fixed.
- Controller and service survivors outside the S1 lines: not S1's; covered by host suites the filter leaves out.

## Frontend (StrykerJS)

Configs: `stryker.S1.frontend.json`, `vitest.stryker.S1.ts` (copied to `Lighthouse.Frontend/` for the run, removed afterwards). Scope: the 58 line ranges S1 changed in 17 production files (tests excluded), `perTest` coverage, incremental file `reports/mutation/stryker-incremental-S1.json` (not committed). The five approved oracle files ran as part of the spec set and were not edited.

| view | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| First run | **85.83 %** | 127 | 109 | 17 | 1 | 9 m 35 s |
| After the kill round (incremental) | **94.49 %** | | 120 | 6 | 1 | |

`git status` after the runs: clean apart from the new files of this run and the three test files below.

### Closed by this pass
- `useLevelItemWords.test.tsx`: levels arriving out of order and a level four above the Teams (nearest level below decides `sizedBy`), and the Teams level once the levels are read (`sizedBy` null).
- `CategorySelector.test.tsx`: the portfolio chip is named with the term for the unit's items, no other chip is.
- `TerminologyContext.test.tsx`: `TerminologyOverride` names its own terms, leaves the others to the outer list and follows a change of its terms.

### Accepted survivors
- useLevelItemWords 13 (`>` to `>=` on ordinals: two levels never share an ordinal; equivalent), 24 (`?? []` fallback while the levels are not read; the `find` finds nothing for either value; equivalent), 28 (the fallback object literal is reached only by an unmapped level; nothing renders it differently).
- widgetInfoMetadata 31 (empty string for a help sentence the test does not read in this wording).
- PortfolioMetricsView 41 and 45 (empty object / array literals of a default prop that the view never reads when the data is present).

## S1 re-run after the walkthrough fixes

Backend: N/A. No backend file changed since its run at `98aec1431`.

Frontend (StrykerJS): `git diff 98aec1431 HEAD -- Lighthouse.Frontend/src` changed 9 production files (`ProcessBehaviourChart.tsx`, `useLevelItemWords.ts`, `CountedItems.ts` new, `ItemWords.ts`, `BaseMetricsView.tsx`, `FeatureSizePercentilesWidget.tsx`, `ItemSizeWord.tsx`, `PbcOverTimeWidget.tsx`, `widgetNodes.tsx`). Their ranges in `stryker.S1.frontend.json` now follow the changed lines at HEAD; the other files keep their earlier ranges. `ProcessBehaviourChart*.test.tsx` joined the spec set in `vitest.stryker.S1.ts`. Run with `--incremental` (`perTest`); the five approved oracle files were not edited.

| view | score | tested | killed | survived | no coverage | error | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Incremental, before the kill round | **95.07 %** | 143 | 135 | 6 | 1 | 1 | 4 m 14 s |
| Incremental, after the kill round | **96.48 %** | 143 | 137 | 4 | 1 | 1 | 2 m 55 s |
| Full `--force` run, same code | **96.48 %** | 143 | 137 | 4 | 1 | 1 | 7 m 06 s |

Gate (80 %) met. `git status` after the runs shows only the edits of this commit.

### Closed by this pass
- `ProcessBehaviourChart.test.tsx`: a chart given words for an empty range still shows the service's own reason when the baseline is missing (only an insufficient-data status uses the words).
- `BaseMetricsView.test.tsx`: the info of the size widget tells what the unit's size counts once the page names it (the `sizedBy` wiring into the info owner).

### Accepted survivors
- useLevelItemWords 13 (`>` to `>=` on ordinals; two levels never share one, equivalent), 24 (`?? []` fallback; `find` on either value finds nothing, equivalent), 28 (fallback object literal for an unmapped level, not rendered differently).
- useLevelItemWords 27 (`level === TEAM_LEVEL` to `false`): a test added in this pass (`name the Teams' items as Work Items, not Features, before the levels are read`) fails under this mutation when I applied it by hand, but Stryker still reports the mutant as survived in both the incremental and the `--force` run, and the test is not named in its list. Cause not found; not claimed as killed.
- widgetInfoMetadata 31: empty string for a help sentence no test reads in this wording (unchanged line, as before).

## S2 — Access (Models/Authorization, Models/Auth, Modules/Access, ApiKeyController, the new Swagger filter)

Run 2026-12-18 against the lane @ `ff3e7a503`. Config: `stryker.S2-access.backend.json`. Filter: 29 unit and in-process port
test classes by name, `perTest`, concurrency 3. `CreateRightsAcceptanceTest` is listed under `allowed-slow-classes`: despite its name
it builds the service over an in-memory database and starts no host. Wall clock 11 m 36 s. 585 mutants tested out of 26680 created.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| First run, raw, 27 whole files | **84.50 %** | 529 | 56 | 41 |
| First run, S2-changed lines only (new files whole) | 77.8 % | 98 | 25 | 3 |

The raw number passes the gate. The S2-changed-lines number does not, so this pass added tests for each survivor that is a real gap (below).

### Kill round
Config `stryker.S2-access.kill.backend.json`: `mutate` narrowed to the three files with S2-line survivors (`RbacAdministrationService.cs`,
`ReplacedScopeValuesAreDeprecatedFilter.cs`, `StoredUnitKind.cs`); filter = the three new or changed classes plus the 17 classes of the first
run whose tests cover those files (read from the first run's report). Config check `OK: 20 include terms`. `perTest`, concurrency 3,
run 2026-12-18 on the lane @ `66c7ed6d2`, wall clock 9 m 52 s, 335 mutants tested.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| Kill round, raw, the 3 whole files | 87.13 % | 325 | 10 | 38 |
| Kill round, S2 lines of the 3 files | 98.0 % | 50 | 1 | 0 |
| Same 3 files' S2 lines in the first run | 72.9 % | 35 | 15 | 1 |
| **S2 lines, all 27 files, after the kill round** (first run's figures for the other 24 files) | **89.7 %** | 113 | 11 | 2 |

Per file, S2 lines, first run → kill round: `ReplacedScopeValuesAreDeprecatedFilter` 0/3 → 3/3; `StoredUnitKind` 3/4 → 4/4;
`RbacAdministrationService` 32/44 → 43/44 (613, a no-coverage block removal in the first run, is now killed too).

The one survivor left, RbacAdministrationService 751 (`ThenBy(LevelId)` to `ThenByDescending`; the first run reported it at 748, the start
of the chain, and this pass had wrongly taken it for the scope-kind order, which `The_rules_of_one_group_are_listed_by_scope_kind` kills):
closed after the round by `UnitMembersAndGroupRulesTest.The_rules_of_one_group_on_upper_units_are_listed_by_the_level_of_their_unit`.
Seen failing with the mutation applied by hand (`Expected: 2 But was: 3`), then restored; no further Stryker run, so the 98.0 % above is the
measured figure. The kill round's 10 whole-file survivors (RbacAdministrationService 43, 100, 139, 538, 836, 931, 1050, 1105, 1149) are on
lines S2 did not change.

Whole-file survivors outside the S2 lines (mostly `RbacAdministrationService.cs`, 1418 lines, whose untouched paths are pinned by host suites the
filter leaves out, and `ApiKeyController.cs` 51/74/137/138) are not S2's and are not triaged here.

### Tests added for S2-line survivors
- `UnitMembersAndGroupRulesTest` (new, in-memory service, no host):
  - a member reads Admin when any row on the unit is an admin row, Viewer otherwise, and no role from the other kind's old admin role
    (RbacAdministrationService 629 `&&`→`||`, 633 `true` and `Any`→`All`);
  - members listed by display name then email (635, two ordering mutants);
  - the access summary lists administered units by level then number (456, two ordering mutants);
  - removing a group rule removes its twin and leaves every rule that differs in group, role, level or number (977, four logical mutants);
  - the rules of one group are listed by scope kind (750), by the level of their unit (751, added after the kill round), and on a unit the
    admin rule before the viewer rule (775).
- `ReplacedScopeValuesAreDeprecatedFilterTest` (new, builds the document from the service collection, no host): the deprecation text on the
  `PermissionScopeType` and `UserRole` schemas (the filter's two strings and its block removal, lines 16, 18, 24).
- `StoredUnitKindTest`: a Team is stored as the Team report owner kind (StoredUnitKind 26, `true` mutant).

`RbacAdministrationServiceTest`, `OpenApiExactDocumentTest`, `PermissionScopeTest` and `StoredRoleTest` are approved S2 oracle files and were not edited;
the tests went into new classes instead.

### Accepted survivors (S2 lines)
- `ArgumentNullException.ThrowIfNull` statement removals: ApiKeyPermission 34, RbacGroupMapping 36, RbacGroupMappingSummary 22, UserPermission 34,
  AskedScope 16, ApiKeyService 29. Every caller passes a non-null value under nullable annotations; without the guard a null still throws
  (a `NullReferenceException` on the next line). Defensive guard, not behaviour.
- RoleInScope 42 and 49 (`??` operands swapped): organisation, all-units and own-unit readings are mutually exclusive for any rule, so the order
  of the fallbacks cannot change the answer. Equivalent.
- EffectiveAccess 98 (`ownerGives > 0` to `>= 0`): with 0 the key row's own role must also give 0 on a unit, so it grants nothing either way.
  Equivalent.
- EffectiveAccess 175 (`>` to `>=`): equal priority on a unit means the same role, or two roles that both give nothing there; the private
  answer differs only between roles that read and write nothing. Equivalent.
- PermissionScope 52 (exception text of a scope that is never written) and 54 (`ToString` of the unreadable scope, read by no answer): message text,
  no coverage.

### Not mutated (Access)
- `AuthorizationController.cs` (575 lines, one S2 line: `request.Level` passed to the group-rule creation); pinned by `AuthorizationControllerTest`
  and the group-rule rows of `SystemAdminAndGroupRulePoliciesTest`.
- `Data/LighthouseAppContext.cs` (1221 lines, the report owner's unit key and index): a Reports change; pinned by the migration and model checks, left to the
  Reports run.
- `IApiKeyService`, `IRbacAdministrationService`, `IScopedRow`: interfaces, no mutants. `ApiDocumentConfiguration.cs`: one registration line, pinned by
  `ReplacedScopeValuesAreDeprecatedFilterTest` (the descriptions are absent without it).

## S2 — Reports (the report controllers, Models/Reports, Modules/Reports/Application, ReportRepository)

Run 2026-12-18 against the lane @ `d2be10bdf`. Config: `stryker.S2-reports.backend.json`. `mutate` = the 23 Reports files S2 changed
(`git diff --name-only $(git merge-base HEAD origin/main) HEAD`, interfaces left out). Filter: 34 unit and in-process port test classes by
name (the Reports unit tests under `Modules/Reports`, `ReportTest`, `ReportRepositoryTest`, `ReportsControllerTest`, `TeamReportsControllerTest`,
`ReportNotesControllerCallerTest`, the port scenarios of `Acceptance/BaselineReportCreation` and `Acceptance/ReportNotes`,
`RolesAndReportsOnAnyLevelTest`, `OwnersThroughTheUnitTest`; none starts a host). Config check `OK: 34 include terms`. `perTest`,
concurrency 3. Wall clock 8 m 44 s. 253 mutants tested out of 26680 created; 385 tests.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| First run, raw, 23 whole files | **91.32 %** | 242 | 11 | 12 |
| First run, S2-changed lines only (new files whole) | 95.3 % | 61 | 0 | 3 |

Six files have no mutants at all (one-line delegations or plain records): `TeamReportsController`, `PortfolioReportsController`,
`TeamReportNotesController`, `PortfolioReportNotesController`, `ReportBulkOutcomes`, `NewReportsForOwnersRequest`.

S2-line survivors, all three in `ReportsController.ReadableOwners` (no coverage: the reports list and the creation options are reached only
by host suites the filter leaves out): 31 (`!row.Owner.Unit.IsUpper` negated) and 39 (the upper/leaf conditional forced `true` and `false`).

Whole-file survivors outside the S2 lines (not S2's, not triaged here): Report 21/23/29 (strings), ReportReadModels 76, ReportMetricCatalog 13,
ReportCommands 83/87/139 (two), ReportQueries 119/129/167, ThenAndNowTemplate 80/82/95/97/160 (strings), ReportRepository 47/51/123.

### Kill round (Reports)
Config `stryker.S2-reports.kill.backend.json`: `mutate` narrowed to `ReportsController.cs`, the one file with S2-line survivors; filter =
`ReportsControllerTest`, the only class of the first run that covers it (read from the first run's report). Config check `OK: 1 include terms`.
`perTest`, concurrency 3, run 2026-12-18 on the lane @ `02bfe7691` plus the new test, wall clock 2 m 03 s, 16 mutants tested.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| Kill round, raw, `ReportsController.cs` whole | 100 % | 16 | 0 | 0 |
| Same file in the first run, raw | 81.3 % | 13 | 0 | 3 |
| **S2 lines, all 23 files, after the kill round** (first run's figures for the other 22 files) | **100 %** | 64 | 0 | 0 |

### Tests added for S2-line survivors (Reports)
- `ReportsControllerTest.The_reports_list_asks_each_owner_by_its_own_level_so_a_Team_and_a_Portfolio_sharing_a_number_stay_apart`
  (controller built with mocks, no host): Team 1, Team 2, Portfolio 1 and Portfolio 3, where the caller may read Team 2 and Portfolio 1; the
  list is asked for exactly Team 2 and Portfolio 1. Kills ReportsController 31 (the leaf-unit filter negated) and 39 (the level conditional
  forced either way), all three re-measured by the kill round.

### Accepted survivors (S2 lines, Reports)
None.

### Not mutated (Reports)
- `Data/LighthouseAppContext.cs` (10 S2 lines of 1221: the report owner's unit key, level column and index): mutating it whole would bury those
  lines under untouched model configuration. Pinned by the `NameReportOwnersByUnit` migrations, `ReportRepositoryTest` (rows stored and read by
  their unit) and `OwnersThroughTheUnitTest` and `RolesAndReportsOnAnyLevelTest` (reports on upper units of any level round-trip).
- `Modules/Reports/ReportsModule.cs`: a rename only, no behaviour; the registrations are pinned by the port scenarios that resolve the services.
- `IReportMetric`, `IReportOwnerLookup`, `IReportTemplate`: interfaces, no mutants.

## S2 — Frontend (the unit Access tab, the role model, the API-key scope picker, Everyone signed in)
Config `stryker.S2.frontend.json` with `vitest.stryker.S2.ts` (specs: ScopedMembershipManager, ScopedGroupMappingManager, useScopedAccess,
useUnitLists, the Team and Portfolio Access tabs, `Settings/ApiKeys`, `Settings/Rbac`). `mutate` = the S2-changed line ranges of the 11
production files (`git diff -U0 $(git merge-base HEAD origin/main) HEAD`; `UnitAccessTab.tsx` whole). StrykerJS 10.1, `perTest`,
concurrency 2, `inPlace` (git status clean after the run), run 2026-12-18 on the lane @ `dcbc7fd06`, wall clock 8 m 38 s, 176 mutants.

| file | killed | survived | no coverage | score |
| --- | --- | --- | --- | --- |
| ScopedMembershipManager.tsx | 0 | 11 | 1 | 0 % |
| UnitAccessTab.tsx | 5 | 0 | 0 | 100 % |
| useScopedAccess.ts | 1 | 0 | 0 | 100 % |
| useUnitLists.ts | 13 | 9 | 3 | 52 % |
| RbacModels.ts | 4 | 8 | 0 | 33.3 % |
| UpperUnitDetail.tsx | 8 | 0 | 0 | 100 % |
| ApiKeysSettings.tsx | 15 | 9 | 2 | 57.7 % |
| ScopeRowList.tsx | 39 | 32 | 6 | 50.6 % |
| EveryoneSignedInSection.tsx | 2 | 0 | 0 | 100 % |
| LeafUnitDetail.tsx | 8 | 0 | 0 | 100 % |
| **First run, S2 lines** | **95** | **69** | **12** | **53.98 %** |

Below the gate; the kill round follows.

### Kill round (frontend)
Same config, `--force` (a plain re-run of all 176 mutants), with two `.test.ts` globs added to `vitest.stryker.S2.ts` for the new
function tests. Run 2026-12-18 on the lane @ `a75d10229` plus the kill round, wall clock 6 m 15 s; git status clean after the run.
The only production change: the scope-row rules in `ScopeRowList.tsx` are exported (`export` on the same lines, so the line ranges hold),
so they are asserted as functions rather than through the dialog.

| file | killed | survived | no coverage | score |
| --- | --- | --- | --- | --- |
| ScopedMembershipManager.tsx | 12 | 0 | 0 | 100 % |
| UnitAccessTab.tsx | 5 | 0 | 0 | 100 % |
| useScopedAccess.ts | 1 | 0 | 0 | 100 % |
| useUnitLists.ts | 21 | 2 | 2 | 84 % |
| RbacModels.ts | 12 | 0 | 0 | 100 % |
| UpperUnitDetail.tsx | 8 | 0 | 0 | 100 % |
| ApiKeysSettings.tsx | 21 | 5 | 0 | 80.8 % |
| ScopeRowList.tsx | 74 | 2 | 1 | 96.1 % |
| EveryoneSignedInSection.tsx | 2 | 0 | 0 | 100 % |
| LeafUnitDetail.tsx | 8 | 0 | 0 | 100 % |
| **Kill round, S2 lines** | **164** | **9** | **3** | **93.18 %** |

### Tests added (frontend)
- `ScopeRowList.rules.test.ts` (function, no render): scope-type value, offered access, access to wire role and back (TeamAdmin and
  PortfolioAdmin from an older server read as write access), choosing System clears the level. Kills ScopeRowList 42–83.
- `RbacModels.test.ts` (function): `asUnitRole` reads UnitAdmin, TeamAdmin and PortfolioAdmin as the unit's admin and Viewer as a viewer.
  Kills RbacModels 58–59.
- `ScopedMembershipManager.test.tsx`, one new test, one render: with `UNIT_ROLES` the buttons read Admin, Viewer; a PortfolioAdmin member
  shows "Admin" and the Admin button held; a member without a role shows "No access" and nothing held. Kills ScopedMembershipManager
  33–39 and 131, and RbacModels 49 (the `UnitAdmin` role word).
- `useUnitLists.ofLevels.test.tsx` (hook): units keyed by level as id and name; another set of levels gets its own answer; nothing asked
  while the levels are unknown or the caller passes `enabled: false`. Kills useUnitLists 83 (the key) and 85 (`enabled`).
- `CreateApiKeyDialogScopeOptions.test.tsx` (one dialog render each): units not asked before the scope section opens (171); a loading look
  while the levels are on their way, then every level (177); only System when the units cannot be loaded (181, 185).
- `F_FE_2_ApiKeyListScopesColumn.test.tsx`, existing WS test: a UnitAdmin scope added to the same render shows "Admin · Platform"; the two
  unanchored regex matchers became exact chip texts. Kills ApiKeysSettings 88.

### Accepted survivors (frontend, S2 lines)
- useUnitLists 73, 76 (no coverage) and 83 `["Stryker was here"]`: the `levels ?? []` fallback runs only while the levels are unknown, and
  then the read is disabled, so the ask never runs and the key is never used. 83 `""` for `"of-levels"`: the key stays distinct from every
  single-level key (those end in a number), so nothing collides. Equivalent.
- ScopeRowList 139 (three): `targets` of a row without a level; `unitsOfLevel.get(undefined) ?? []` is also empty, and a row without a
  level has its unit select disabled, so a placeholder entry cannot be seen or chosen. Equivalent.
- ApiKeysSettings 75: a System row sent with `level: undefined` serialises to the same JSON as one without the key. Equivalent.
- ApiKeysSettings 155 and 237: the picker's levels are shown only once `scopeDataLoaded`, and the effect sets them before that flag every
  time the section opens, so the initial and reset values are never on screen. 186 and 238: dropping `setUnitsOfLevel(new Map())` leaves the
  value as an empty map or the previous dialog's map, which the next open replaces before it is shown. Equivalent.

## S3 — Backend (Deliveries by hand on any level)

Run 2026-12-19 against the lane @ `1956ab869`. Config: `stryker.S3.backend.json`. `mutate` = the 10 production files S3 changed
(`git diff --name-only 6ea901c27..HEAD`), `DeliveriesController.cs` whole (784 lines, 34 changed) and reported per file and by S3 line.
Filter: 36 unit and in-process port test classes by name (the Deliveries controller and DTO tests, the Promises application and policy
tests, `DeliveryRepositoryTest`, `ItemOutlookTest`, `UpperItemOutlooks*Test`, the port scenarios `DeliveriesByHandOnAnyLevelTest`,
`UpperItemDatesAndProgressTest`, `DeliveryClosureRecordTest`, `DeliveryDateFromCompletionOutlookTest`; none starts a host). Config check
`OK: 36 include terms`. `perTest`, concurrency 3. Wall clock 10 m 7 s. 308 mutants tested out of 26770 created; 397 tests.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| First run, raw, 10 whole files | **80.91 %** | 267 | 41 | 22 |
| First run, S3-changed lines only | 70.5 % | 31 | 11 | 2 |

| file (first run, whole file) | killed | survived | no coverage | S3 lines killed / survived / no coverage |
| --- | --- | --- | --- | --- |
| `API/DTO/DeliveryWithLikelihoodDto.cs` | 11 | 8 | 0 | 5 / 5 / 0 |
| `API/DeliveriesController.cs` | 135 | 15 | 16 | 2 / 0 / 2 |
| `Modules/Forecasting/Contracts/ItemOutlook.cs` | 16 | 0 | 0 | 0 / 0 / 0 (3 compile errors) |
| `Modules/Promises/Application/DeliveryContents.cs` | 8 | 1 | 0 | 8 / 1 / 0 |
| `Modules/Promises/Application/DeliveryContentsReader.cs` | 3 | 1 | 0 | 3 / 1 / 0 |
| `Modules/Promises/Application/DeliveryMetricValuesProjector.cs` | 31 | 2 | 0 | 0 / 0 / 0 |
| `Modules/Promises/Application/Policies/DeliveryForecastPublishingHandler.cs` | 5 | 1 | 0 | 0 / 0 / 0 |
| `Modules/Promises/Application/Policies/DeliveryMetricSnapshotRecordingHandler.cs` | 3 | 5 | 0 | 0 / 2 / 0 |
| `Modules/Promises/Domain/DeliveryMetrics.cs` | 22 | 0 | 0 | 0 / 0 / 0 |
| `Services/Implementation/Repositories/DeliveryRepository.cs` | 33 | 8 | 6 | 13 / 2 / 0 |

The raw number passes the gate; the S3-changed-lines number does not, so this pass added tests for each S3-line survivor that is a real gap.

### Kill round (S3 backend)
Config `stryker.S3.kill.backend.json`: `mutate` narrowed to the three files with killable S3-line survivors (`DeliveryWithLikelihoodDto.cs`,
`DeliveriesController.cs`, `DeliveryContents.cs`); filter = the new `DeliveryContentsTest` plus the 14 classes of the first run that cover
those files. Config check `OK: 15 include terms`. `perTest`, concurrency 3, run 2026-12-19 on the uncommitted kill-round tests over
`1956ab869`, wall clock 4 m 33 s, 180 mutants tested.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| Kill round, raw, the 3 whole files | 83.51 % | 162 | 18 | 14 |
| Kill round, S3 lines of the 3 files | 100 % | 23 | 0 | 0 |
| Same 3 files' S3 lines in the first run | 68.2 % | 15 | 5 | 2 |
| **S3 lines, all 10 files, after the kill round** (first run's figures for the other 7 files) | **88.6 %** | 39 | 5 | 0 |

### Tests added for S3-line survivors
- `DeliveryWithLikelihoodDtoTest`:
  - `A_Delivery_that_holds_no_work_shows_no_progress_rather_than_a_number_divided_by_nothing` (DeliveryWithLikelihoodDto 123, the
    `totalWork == 0` guard forced `false`, which made the progress `NaN`);
  - `A_Delivery_chosen_by_rules_shows_its_stored_rules_and_their_mode` (135, the stored rule set dropped for an empty one; it also kills
    the three 130 mutants, which with stored rules turn the read into an empty set).
- `DeliveriesControllerTest`:
  - `Creating_a_Delivery_on_a_unit_that_is_gone_says_which_unit_was_not_found` (DeliveriesController 159, no coverage before);
  - `Pointing_a_Delivery_at_a_Release_when_its_unit_is_gone_says_which_unit_was_not_found` (313, no coverage before).
- `DeliveryContentsTest` (new, unit, no host): `An_item_above_the_Teams_counts_the_items_below_it_and_never_also_its_own_Work_Items`
  (DeliveryContents 60, the `continue` removed, which added the item's own Work Items on top of the items below it).

The two touched classes also lost two comments that cited a story number instead of the reason.

### Accepted survivors (S3 lines)
- DeliveryContentsReader 35 (the empty-list short cut forced to ask the outlook reader anyway): the reader answers an empty question with
  an empty dictionary, so the answer is the same; only one read is saved. Equivalent.
- DeliveryMetricSnapshotRecordingHandler 57 and 65: log message text (debug and error lines). Message text, not behaviour.
- DeliveryRepository 31 (`SingleOrDefault` to `Single` on the owner's level): differs only when the upper unit does not exist; the
  controller answers 404 before `Add` for a missing unit, and the foreign key refuses the save anyway. Defensive, unreachable through
  the public port.
- DeliveryRepository 86 (`string.Empty` in the parent-reference filter): differs only for an item stored with an empty reference id,
  which no tracker produces. Equivalent in practice.

Whole-file survivors outside the S3 lines (DeliveriesController 95, 129, 198, 349, 399, 444, 474, 511, 513, 525, 677, 693 and its
no-coverage source and publish paths, which S4 owns; DeliveryRepository 110-156; DeliveryMetricValuesProjector 82;
DeliveryForecastPublishingHandler 73; the handler's other log lines) are not S3's and are not triaged here.

### Not mutated (S3 backend)
- Rename-only changes: `Models/Delivery.cs`, `API/DeliveryNotesController.cs`, `UpperUnitUpdater.cs`, `IDeliveryRepository.cs` (an
  interface, no mutants).
- `Data/LighthouseAppContext.cs` (1230 lines, 14 changed mapping lines for the owner's level column): mutating it whole would bury the
  change. The mapping is pinned by `DeliveriesByHandOnAnyLevelTest.A_Delivery_of_Changes_added_by_hand_on_the_Program_is_saved_and_listed_under_the_Program_only`
  (the save row, real SQLite through the port) and by `DeliveryRepositoryTest`.

## S3 — Frontend (the Overview Deliveries chip, the Cannot-forecast tooltip, the Deliveries tab, the Delivery service)

Run 2026-12-19 against the lane @ `7679e5a82`. Config: `stryker.S3.frontend.json`, `vitest.stryker.S3.ts`. `mutate` = the S3-changed
line ranges of `DataOverviewTable.tsx`, `DeliveriesChips.tsx`, `CannotForecastTooltip.tsx`, `DeliverySection.tsx`, `useDeliveryManagement.ts`,
`UpperUnitDeliveryView.tsx` and `DeliveryService.ts` (`git diff -U0 6ea901c27..HEAD`, 49 ranges). `perTest`, `--force` for the first run,
incremental for the kill round. 32 mutants; most changed lines are renames, imports and types, which carry none.

| run | score | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- |
| First run | 75.00 % | 24 | 8 | 0 | about 2 min |
| **Kill round** (incremental) | **81.25 %** | 26 | 6 | 0 | under 1 min |

### Tests added (frontend)
- `CannotForecastTooltip.levels.test.tsx`: `puts a space between the sentences of several reasons` (CannotForecastTooltip 58, the
  separator of the reasons emptied, which ran the sentences together).
- `useDeliveryManagement.test.ts`: `fetches the Deliveries of the other unit when the unit changes` (useDeliveryManagement 215, the
  fetch's dependency list emptied, which kept the first unit's Deliveries after moving to a unit on another level).

### Accepted survivors (frontend, S3 lines)
- DeliveriesChips 91 (two mutants on the link's `textDecoration` style) and DeliverySection 253, 254 (the chip's colour and text-colour
  strings): styling, not behaviour; no test reads computed colours.

### Closed by this pass (frontend, S3 lines)
- CannotForecastTooltip 73 (the separator in the term-words tooltip, used when no reason names a level):
  `CannotForecastTooltip.levels.test.tsx`: `puts a space between the sentences of several reasons that name no level`. Red with the
  separator emptied (`join("")`), green restored.
- DeliverySection 235 (`|| deliveryLikelihood === null` forced `false`): equivalent, no test added. A row rendering a Delivery with
  `likelihoodPercentage: null` and no `teamsWithoutForecast` or `outlookReasons` stayed green under the mutant. The chip's label comes from
  `whatTheHeaderChipSays`, which tests `likelihoodPercentage === null` itself, and with no reasons the tooltip's title is `""`, which MUI
  does not render. The only difference is an extra `<span>` around the chip. The clause is redundant in production code; removing it is a
  refactor for the slice owner, not a test.

### Not mutated (S3 frontend)
- `UpperUnitOnItsLevel.tsx` (2 changed lines, a prop pass-through) and the test kit `DeliveryDialogTestKit.tsx`: not in this slice's list;
  the prop is pinned by `UpperUnitDeliveryView.test.tsx`.

## S4 — Backend (Deliveries by rule and from the tracker)

Run 2026-12-19 against the lane @ `7db73abdd`. Config: `stryker.S4.backend.json`. `mutate` = the 9 production files S4 changed with
behaviour (`git diff a25928316..HEAD`): `DeliveryUnitWords`, `StructureRead`, `LicenseGuardAttribute`, `DeliverySourceResolver`,
`DeliveryRuleService`, `DeliverySourceSyncService`, `DeliveryRulesController`, `DeliverySourcesController`, and `DeliveriesController`
whole (reported per file; its S4 lines are the new `structureQuery` parameter, the resolve-once of the upper unit, the not-offered
refusal, and the free-tier unit word, hunks 38-40, 144-165, 581-593, 683-715, 774-781, and no survivor sits on one of them).
Filter: 18 unit and in-process port test classes by name (none starts a host; `DeliveriesWireContractTest` left out). Config check
`OK: 18 include terms`. `perTest`, concurrency 3. Wall clock 5 m 46 s. 294 mutants tested out of 26775 created.

| view | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| First run, raw, 9 whole files | **85.03 %** | 267 | 27 | 20 |
| After the kill round (StructureRead only: 23 killed of 27) | 85.19 % for that file, whole set gate met on the first run | | | |

| file (first run, whole file) | killed | survived | no coverage |
| --- | --- | --- | --- |
| `API/DeliveriesController.cs` | 139 | 15 | 14 |
| `API/DeliveryRulesController.cs` | 8 | 1 | 0 |
| `API/DeliverySourcesController.cs` | 30 | 0 | 0 |
| `API/Helpers/DeliveryUnitWords.cs` | 2 | 0 | 0 |
| `Modules/Licensing/Adapters/Http/LicenseGuardAttribute.cs` | 25 | 0 | 0 |
| `Modules/OrganisationSetup/Contracts/StructureRead.cs` | 16 | 5 | 6 |
| `Modules/Promises/Application/DeliveryRuleService.cs` | 15 | 2 | 0 |
| `Modules/Promises/Application/DeliverySourceResolver.cs` | 9 | 0 | 0 |
| `Modules/Promises/Application/DeliverySourceSyncService.cs` | 23 | 4 | 0 |

### Closed by this pass
- `StructureRead` words: the new `UnitSingularOf` and `UnitPluralOf` (Team/Portfolio before the levels are built, the organisation's
  words once built, a level the structure lacks falling back) had 3 survivors and 3 no-coverage mutants on their lines. New unit test
  `StructureReadTest` (7 cases, no host) pins them; kill round `stryker.S4.kill.backend.json` (StructureRead only) killed all of
  them. It also pins `LevelAbove`, `IsRightAboveTheLeaf` and the null query, which the first run left uncovered.

### Accepted survivors
All remaining survivors sit on lines S4 did not change (the rename-only hunks and the pre-existing code of whole-file runs):
- `DeliveriesController` 97, 123, 131, 132, 175, 201, 352, 358, 383, 402, 447, 477, 490, 514, 516, 528, 559-562: the archived-delivery
  and publish-forecast code from earlier slices, outside S4.
- `DeliveryRulesController` 74 (`Any` to `All` on `f.UpperUnits`): the pre-existing blocked-feature line, untouched by S4.
- `DeliveryRuleService` 68 and 82: `continue;` statements on the stored-rule path, untouched by S4 (S4 renamed a parameter only).
- `DeliverySourceSyncService` 15, 16: the `ThrowIfNull` lines, parameter renamed only; 108, 166: catch-block bodies whose text is
  diagnostic logging (marked `Stryker disable`) and whose behaviour is asserted elsewhere.
- `StructureRead` 15, 16 (`Of`), 39 (`NotMigrated.IsRightAboveTheLeaf`), 50 (`LevelRightAboveTheLeafUnits`, `FirstOrDefault` to
  `First`): pre-existing, not S4 lines. After the kill round these four are what remains of that file.
- `UnitPluralOf` has no production caller yet; its words are pinned by the unit test only.

### Not mutated
- Rename-only, left out: `APIHelpers.cs`, `UpperUnitEndpoints.cs`, `IDeliveryRuleService.cs`, `IDeliverySourceResolver.cs`,
  `IDeliverySourceSyncService.cs`.
- `DeliveriesWireContractTest` (starts a host): excluded; the route and wording are pinned at the port by
  `DeliveriesByRuleAndSourceOnAnyLevelTest` and `DeliveryBindingAtThePortTest`.

## S4 — Frontend (the rules and sources calls and query keys)

Run 2026-12-19 against the lane @ `cd0faebb6`. Config: `stryker.S4.frontend.json`, `vitest.stryker.S4.ts`. S4's frontend change is
renames plus behaviour on 9 line ranges: the upper-unit segment of four query keys (`useDeliveryFormQueries`,
`useDeliverySourceOptions`, `useDeliverySources`) and the six rules and sources URLs in `DeliveryService.ts`. 17 mutants (4 files),
`perTest`, concurrency 2. The west-of-UTC spec is left out of the Stryker vitest config because it needs the project clock.

| run | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| First run | 52.94 % | 9 | 6 | 2 |
| After the kill round (incremental, 1 m 17 s) | **100 %** | 17 | 0 | 0 |

First-run survivors (all real): the string parts of the cache keys for the dialog Feature list, the rule schema and the source
options (6 mutants), and the `getRuleSchema` and `validateRules` URLs (2 no-coverage mutants).

### Closed by this pass
- New `useDeliveryFormQueries.test.tsx` (3 hook tests, no host): each dialog query is cached under its exact key naming the upper unit
  and the opening, and asks the service for that unit's id.
- Two rows in `DeliveryService.test.ts`: the rule schema and the rule validation call `/portfolios/{upperUnitId}/delivery-rules/...`
  with the unit's id in the path and the body.

### Accepted survivors
None.

### Not mutated
- Rename-only changes (parameter and prop names in the dialog components, test kit, fixtures).

## S5 — Backend (free-tier guard by place, structure read, refresh eligibility, upper unit updater)

Run 2026-12-19 against the lane @ `bce663384` (slice base `d2a8a1daa`). Config: `stryker.S5.backend.json`, `perTest`, concurrency 3,
config check OK. Whole files mutated (Stryker.NET ignores line ranges): `LicenseGuardAttribute.cs`, `UnitChangeEligibility.cs`,
`DefaultFreeTierLimit.cs`, `LevelPosition.cs`, `StructureRead.cs`, `UnitRefreshEligibility.cs`, `UpperUnitUpdater.cs`. The filter is
unit classes plus two ServicePortHarness acceptance classes (`OneRefreshPerUnitTest`, `FreeTierByPositionTest`, no web host):
`LicenseGuardAttributeTest`, `LicenseGuardAttributeRefusalTest`, `UnitRefreshEligibilityTest`, `OneRefreshPerUnitTest`,
`StructureReadTest`, `LevelPositionTest`, `UpperUnitUpdaterTest`, `FreeTierByPositionTest`, `RefreshLogKeepsTheSyncModeTest`.
`UnitChangeEligibility` and `DefaultFreeTierLimit` have no class of their own; `FreeTierByPositionTest` and the guard tests reach them.

| run | score | killed | survived | no coverage | changed lines killed |
| --- | --- | --- | --- | --- | --- |
| First run (179 tested, 4 m 59 s) | 84.82 % | 162 | 17 | 12 | 64 / 81 |
| After the kill round (186 tested, 4 m 54 s) | **91.10 %** | 174 | 12 | 5 | 75 / 81 (92.6 %) |

Final per file (killed / counted, counted includes no-coverage; changed lines in brackets):
`LicenseGuardAttribute` 46/52 (36/40), `UnitChangeEligibility` 3/3 (3/3), `DefaultFreeTierLimit` 6/8 (6/7), `LevelPosition` 29/29 (no changed
mutable lines), `StructureRead` 39/40 (13/13), `UnitRefreshEligibility` 8/8 (4/4), `UpperUnitUpdater` 43/51 (13/14).

### Closed by this pass
- `StructureReadTest`: the position and level-at-place answers of the pre-levels and the built structure, the unit count of a held
  level and none for another, the level right above the leaf units (killed 9 of the 13 changed-line survivors in `StructureRead`).
- `LicenseGuardAttributeTest`: a change of a stored upper unit on a level the structure does not hold is answered 500.

### Accepted survivors
- `LicenseGuardAttribute` line 79 (`units == null && structure == null`) and line 82: the 500 for a missing service; the repository-not-registered
  test covers one of the two services, an unregistered half is a wiring fault no request reaches.
- `LicenseGuardAttribute` lines 86 and 101 (`levelOfTheStoredUnit` start value, `position is not null`): they differ only for a level named by the route key
  that the structure does not hold, where the guard leaves the answer to the controller (404); no test pins that hand-off.
- `LicenseGuardAttribute` lines 141 and 142, `DefaultFreeTierLimit` lines 19 and 33, `UpperUnitUpdater` lines 62 to 65, 87, 107, 200 and 267:
  log calls and their wording, and the optional-logger statement; the tests assert that nothing is logged at the wrong level, not the wording.
  `UpperUnitUpdater` line 62 (un-negation of the save result) only picks which log line is written.
- `StructureRead` line 81: `FirstOrDefault` to `First` on a level the structure certainly holds (only called after `Held` found it), equivalent.

### Not mutated
- `TeamUpdater.cs` and the three controllers: their only change is an attribute argument or one line, covered by the guard tests.

## S5 — Frontend (levels box, level names dialog, name tips)

Run 2026-12-19 against the lane @ `bce663384`. Config: `stryker.S5.frontend.json`, `vitest.stryker.S5.ts` (include
`src/pages/Settings/Organization/**`), `perTest`, concurrency 2. Mutated: the changed ranges of `LevelsBox.tsx` (2, 23, 35-36, 43-72, 148-155,
258-261, 281-289) and `LevelNamesDialog.tsx` (14-26, 77, 86), and all of `LevelNameTipButton.tsx` and `levelNameTips.ts`. `git status` clean after both runs.

| run | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| First run (75 mutants, 3 m 30 s) | 80.00 % | 60 | 9 | 6 |
| After the kill round (incremental) | **90.67 %** | 68 | 7 | 0 |

### Closed by this pass
Two rows in `LevelsBox.frozenNotice.test.tsx`: a five-level organisation (digits for the count, three frozen levels joined with commas and a closing
and) and the exact two-level sentence.

### Accepted survivors
- Line 46 (the count text for a number without a word is an empty string): the fallback is the `5 levels` row, killed through the sentence; the remaining mutant
  rewrites the unused literal of the table entry for key 0.
- Lines 65 (3 mutants): `holds.length <= 2` boundary and its separator for exactly one level: the one-level sentence has no second part, the join of a single item is the same for either branch.
- Lines 285 (2 mutants), 286: the frozen-notice guard when no level is frozen is hidden by the license answer arriving after the sentence; style-only `sx` object on 286.
- Line 259: the `?? []` fallback while the levels load is only reached before the first answer, when nothing is shown.

## Close-out — feature C and the fix feature (backend only)

Run 2026-12-19 against `a47a2d43f`. Config: `stryker.close.backend.json` (copied from `stryker.S5.backend.json`, config check OK), `perTest`, concurrency 3,
213 mutants tested, 5 m 18 s. Whole files mutated: `ForecastController.cs`, `LicenseGuardAttribute.cs`, `StructureRead.cs`, `OrganisationStructureQuery.cs`,
`UnitsHeldOn.cs`, `UpperUnitUpdater.cs`. Filter: `ForecastControllerTest`, `LicenseGuardAttributeTest`, `LicenseGuardAttributeRefusalTest`, `StructureReadTest`,
`OrganisationStructureQueryTest`, `UpperUnitUpdaterTest`, `FreeTierByPositionTest`; no host class. Changed lines are those of `git diff 538ec01be..HEAD`
(S5 files) and `git diff 601e9a188..HEAD` (`ForecastController.cs`).

| run | score | note |
| --- | --- | --- |
| First run | **84.47 %** | gate met |
| Kill round, `OrganisationStructureQuery` only (`stryker.close.kill.backend.json`, 14 tested) | 100 % | file went from 8 killed / 6 open to 14 / 0 |

First run per file (killed / killed + survived + no coverage; changed lines in brackets): `ForecastController` 39/51 = 76.5 % (changed lines 2/2),
`LicenseGuardAttribute` 47/54 = 87.0 % (changed lines 3/3 mutable), `StructureRead` 49/50 = 98.0 % (changed 10/10), `OrganisationStructureQuery` 8/14 = 57.1 % (no
mutable changed line), `UnitsHeldOn` no mutants, `UpperUnitUpdater` 42/50 = 84.0 % (changed lines: only compile-error mutants).
Every mutant on a changed line was killed or not mutable.

### Closed by this pass
- `OrganisationStructureQueryTest`: a built structure reads each level's unit count; upgrade notes read by connection name then unit name, and a dismissed type
  hides only the line of its own connection (killed the ordering, dismissal and unit-count survivors, 6 mutants).

### Accepted survivors
- `ForecastController` lines 109, 119, 132, 133, 157-175: forecast input validation and its message texts, untouched by this fix and pinned by host tests this run leaves out.
- `LicenseGuardAttribute` lines 82, 86, 107, 147, 148: the missing-service 500, the start value and `position is not null` for a route key naming a level the structure does not hold
  (the guard leaves it to the controller, 404), and log wording; same reasons as the S5 run.
- `StructureRead` line 94: `FirstOrDefault` to `First` on a level already found by `Held`, equivalent.
- `UpperUnitUpdater` lines 62-65, 87, 107, 200, 262: log calls and wording and the un-negated save result that only picks the log line; same as the S5 run.
