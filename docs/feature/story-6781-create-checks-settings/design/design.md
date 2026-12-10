# #6781 Creating a Team or Portfolio checks the same settings rules as editing it

Prepared 2026-12-10. Documents only; nothing in the repository was edited. Paths are under `Lighthouse.Backend/Lighthouse.Backend/` unless stated. Note: the brief says `TeamsController` for create; the update lives in `TeamController` (singular), create in `TeamsController`.

## 1. What it changes

Team create and Portfolio create run the same settings checks, in the same order, with the same refusal text and status (400) as the update of the same unit. This is a behaviour change: a create that today stores a value an edit would refuse now answers 400. Stays as it is: every check's message and the 400 status, the license/RBAC guards, the `/validate` endpoints, demo data, stored rows (reading never validates), schema, routes, DTO shapes.

## 2. Facts (today)

Update order, Team (`API/TeamController.cs:214-272`, `RefusalOf`): baseline (217) -> state mappings (229) -> refinement (235) -> throughput history (241-243) -> staleness 0-365 (246, 275-286) -> owner-setting refusals (252) -> rule sets: forecast filter, blocked, stage rules (257, 295-308) -> cycle-time, only when `CanUsePremiumFeatures` (263-269). All refusals are `BadRequest(...)`: a string, or a list of strings for mappings, refinement and cycle time.

Update order, Portfolio (`API/PortfolioController.cs:99-151`): baseline (102) -> state mappings (114) -> staleness (120, 125) -> blocked rule set (132) -> owner-setting refusals (140). Portfolio update runs NO refinement, throughput or cycle-time check (not a gap of create; see Q3).

Create, Team (`API/TeamsController.cs:103-186`): baseline (105), state mappings (115), refinement (121), throughput (127), stage rules via `ValidateStageRulesForNewTeam` (132, 187-199), owner-setting refusals (145). MISSING versus update: staleness range, forecast-filter rule set, blocked rule set, cycle-time definitions. Stage rules sit before the owner-setting check here and after it in update (order only matters when a request has two defects).

Create, Portfolio (`API/PortfoliosController.cs:95-146`): baseline (97), state mappings (107), owner-setting refusals (121). MISSING versus update: staleness range, blocked rule set. That is all; nothing else differs.

Messages (the exact text to keep): `Staleness threshold must be between 0 and 365 days.` and `Blocked staleness threshold must be between 0 and 365 days.` (`TeamController.cs:279,284`; copied a second time at `PortfolioController.cs:122,127`); `Blocked rule set is not valid JSON.` / `Forecast filter rule set is not valid JSON.` / `<label> is invalid: unknown field key, unsupported operator, value exceeds maximum length, or rule count exceeds the allowed maximum.` (`API/Helpers/RuleSetValidation.cs:60-80`); cycle time: `A cycle time name is required.`, `End state must come after the start state in the workflow`, `Duplicate cycle time name '<n>'.` (`API/Helpers/CycleTimeDefinitionValidator.cs:12,45,18`).

Duplicates: the 0-365 range constants and the staleness text live once in `TeamController.cs:54-59,275-286` and again as inline strings in `PortfolioController.cs:120-128` (which reads the Team controller's constants). The rule order and the rule choice exist twice (Team update, Team create) and, for Portfolio, twice.

Rule-set checks need a unit with a connection (the schema reads `owner.WorkTrackingSystemConnection.AdditionalFieldDefinitions`, `Modules/WorkItems/Application/BlockedItemService.cs:86`; forecast filter `Modules/Forecasting/Application/ForecastFilterRuleService.cs:84-87`). On update the stored unit gives it. On create the unit exists only after `connectionReader.Find` (`TeamsController.cs:138-141`, `PortfoliosController.cs:114-118`); an unknown connection leaves the navigation null, which is why `ValidateStageRulesForNewTeam` falls back to `new WorkTrackingSystemConnection()` (193-196). The same fallback is needed for the new checks, or an unknown connection id turns into an NRE instead of today's refusal further on.

Omitted settings: DTO ints default 0 (`API/DTO/SettingsOwnerDtoBase.cs:162,165`), so staleness omitted = 0 = in range. Rule-set JSON null/empty/whitespace and a rule set with no conditions return null (`RuleSetValidation.cs:56-58,70`). An empty cycle-time list gives no errors. So omission passes all new checks and must keep passing.

Other creating paths: `UnitLifecycleService.CreateTeam/CreatePortfolio` (`Modules/OrganisationSetup/Application/Units/UnitLifecycleService.cs:~39,~59`) is called only by the two create actions. Demo data adds units straight to the store (`Platform/DemoData/DemoDataService.cs:174,354`) with values from `Factories/DemoDataFactory.cs:36,55` (blocked staleness 5, generated blocked rule set, cycle times it builds) - system-made, no input. No configuration-import path exists (searched controllers for import/configuration: none; database restore is not a unit create). Wizard and edit page both post to the same two create actions.

Existing tests: update table `API/TeamControllerTest.cs:994-1040` (`RefusedSetting`, `Spoil` at 1215-1245 including `StalenessThreshold = 400` and `CycleTime`); `API/TeamsControllerTest.cs`, `API/PortfoliosControllerTest.cs` construct the create controllers; `API/Integration/BlockedItems/BlockedStalenessThresholdValidationTests.cs` covers update only (web host, leave).

## 3. Design

Pattern chosen: one shared check sequence per unit kind, called by update AND create (extract method / shared policy). Rejected: copying the missing checks into the create actions (a third copy, the drift this story removes); a validator class behind a new interface (one implementation, no second caller; YAGNI); doing the value objects now (that is #6782, which the maintainer ordered after this story to stay behaviour-free).

Types (all `API/Helpers`, namespace `Lighthouse.Backend.API.Helpers`, API layer, stays where the checks live today; no new context, no Models change):
- `TeamSettingsChecks` (new, static): `FirstRefusalOf(TeamSettingDto, Team? storedOrNew, bool premium, IForecastFilterRuleService, IBlockedItemService)` returning the first refusal (message string or error list) or none, in the update's order above. Update passes the stored team (null when not found, as today); create passes the new unit with the fallback connection. Owns the staleness range (constants and both messages move here from `TeamController`).
- `PortfolioSettingsChecks` (new, static) with the same shape for baseline -> state mappings -> staleness -> blocked rule set. Uses the same staleness range by calling the Team one or by a tiny shared `StalenessRange` in the same file. One file per type (File layout); two small files.
- `TeamController`, `PortfolioController`, `TeamsController`, `PortfoliosController` call them; their own `RefusalOf`, `ValidateStalenessThresholds`, `ValidateTeamRuleSets`, `ValidateStageRulesForNewTeam` and the inline Portfolio checks go. The owner-setting refusal stays where it is (`OwnerSettingRefusals` is already shared) and is invoked inside the sequence at the update's position.
- Lens (Epics 6455, 6349): no Team/Portfolio-specific invariant is invented; the sequence is plain functions over the DTO, which #6782 later replaces by value objects without touching the order or messages. The sequence takes the unit, not its kind, wherever the check does not depend on it.

Refusals reach the caller exactly as today: the controller does `return BadRequest(refusal)` / the existing `ObjectResult` from `OwnerSettingRefusals`; status 400, same text. `TeamsController` gains `IBlockedItemService`, `PortfoliosController` gains `IBlockedItemService` as constructor parameters (3 test constructions, listed below). The Team create's `premium` flag is `licenseService.CanUsePremiumFeatures()`, already read there at line 149.

Stored rows: untouched. Only input is checked; reads and loads never call these. A stored unit that already breaks a rule still loads and still refuses its next edit, as today. Consequence: cloning such a unit (Copy of ...) is now refused at create, the same as saving it as an edit.

EF: no value object, no mapping, no column change. Nothing to check; the DTO and model are unchanged.

Formal verification: not applicable to this story, because it is a sequence of pure checks with no state machine, concurrency or recovery; the claim "create refuses exactly what update refuses" is a table-driven example test over the shared sequence plus one property-style loop (below). No Quint/TLA+/Agda artefact, so nothing is DESIGN-claimed as proven.

Residue to name: free-tier create still stores the cycle-time definitions it was sent, while free-tier update replaces them by the stored ones (`TeamController.cs:~134-139`). That is not a check, so it stays (Q3).

## 4. Slices (both fast lane: NUnit with mocks, no host)

| # | Slice | Files (approx.) | Rigor |
|---|---|---|---|
| 1 | Team create runs the update's checks: extract `TeamSettingsChecks`, update and create both call it | ~7: `TeamSettingsChecks.cs`, `TeamController.cs`, `TeamsController.cs`, `PortfolioController.cs` (range constants), `TeamsControllerTest.cs`, `TeamControllerTest.cs`, `TeamsControllerAuthorizationTests`/other test constructor sites | standard |
| 2 | Portfolio create runs the update's checks: `PortfolioSettingsChecks`, both call it | ~5: `PortfolioSettingsChecks.cs`, `PortfolioController.cs`, `PortfoliosController.cs`, `PortfoliosControllerTest.cs`, constructor sites | standard |

Slice 2 depends on slice 1 only for the staleness range location; it is releasable alone after it. Each slice is releasable alone: after slice 1 Teams are consistent, Portfolios as before.

Public oracle per slice (driving port: the controller action, `CreateTeam` / `CreatePortfolio`, with mocked ports as the existing tests do; no web host):
- Slice 1. Stimulus: `CreateTeam` with otherwise valid settings and ONE spoiled setting from the update table (staleness 400; blocked staleness -1; forecast-filter JSON that the mocked rule service refuses; blocked rule set refused; cycle time Start=Done, End=New with premium on). Expected: 400 and the same message the update returns for the same spoiled DTO, and `CreateTeam` of the lifecycle port never called. RED today: all of these return Ok and call the lifecycle. Falsifiers: valid DTO with staleness 0/365, omitted rule sets, empty cycle times is accepted (kills a check that refuses too much); the cycle-time check is skipped when the license is free, as on update (kills an unconditional check); a loop over every `RefusedSetting` row asserts create's status and body equal update's (kills drift and message copies). Independently derived expected values: written out as literals from section 2.
- Slice 2. Same shape with staleness 400, blocked staleness 366, blocked rule set refused; RED today: Ok. Falsifiers: accepted at 0 and 365; omitted accepted; update parity loop; an unknown connection id still reaches the existing refusal path and does not throw (guards the fallback).
- Each test must fail for a real defect: shown by deleting the new call from the action (RED) and restored.

## 5. Shared files to list for parallel runs

Edited: `API/TeamController.cs`, `API/PortfolioController.cs`, `API/TeamsController.cs`, `API/PortfoliosController.cs`, new `API/Helpers/TeamSettingsChecks.cs`, new `API/Helpers/PortfolioSettingsChecks.cs`, `Lighthouse.Backend.Tests/API/TeamsControllerTest.cs`, `PortfoliosControllerTest.cs`, `TeamControllerTest.cs`, and the other places that construct `TeamsController`/`PortfoliosController` (3 sites by `new TeamsController(`/`new PortfoliosController(` search; the Architecture tests only name the types).
Ratchet/catalogue: `Lighthouse.Backend.Tests/Architecture/OrganisationSetupMembership.cs` lists `API/Helpers/*` files as staying in the API (157-158): check whether it demands the two new files and add them there if so (the only catalogue entry). `TestHostUseGuardTest.HostUsersStillToMove.cs` is NOT touched (no host test added or moved). No ADR-291 table row edit except the "Create checks fewer rules" paragraph (lines ~123-127): mark done at finalize.
Clash with S10 #6384 (running): `TeamsController.cs` and `PortfoliosController.cs` (the `connectionReader.Find` / `newTeam.WorkTrackingSystemConnection = connection` / `StartOnConnection` lines that B4/C3 turn into id reads, `docs/feature/story-6384-s10-data-ownership/design/feature-b-recut.md:111`), `API/Helpers/OwnerSettingRefusals.cs` (`TheConnectionTheSaveLeavesItOn`), and the two schema readers `BlockedItemService.GetSchema` / `ForecastFilterRuleService.GetSchema` which C3 changes when the unit loses `WorkTrackingSystemConnection`. My fallback connection is exactly what C3 removes. Recommendation: run this story AFTER S10 C3 (then the new checks take the connection by id, no fallback); if it must run earlier, slice 1 and 2 keep the fallback in one place (`...Checks`) so C3 edits one line.

## 6. UI

Does a user see anything new or different: yes, in one place, API/CLI/MCP and the "create from the edit form" path; the create wizard does not change.

- Create wizard (`Common/CreateWizards/CreateTeamWizard.tsx:36-66`, `CreatePortfolioWizard.tsx`): sends staleness 0/0, no rule sets, no cycle times. It can set none of the refused values, so it cannot hit a new refusal. Its server errors: `useCreateWizard.ts:318-338` `handleCreate` has try/finally and no catch, so a refused create is an unhandled rejection with no message (the inline `ApiError` display exists only for the configure step's `/validate`, `useCreateWizard.ts:227-244`). Same today for a license 403 or an item-type refusal; the new refusals cannot reach it.
- Create via the settings form (`/teams/new` and clone "Copy of ..." in `pages/Teams/Edit/EditTeam.tsx:53-70`, sharing `ModifyTeamSettings` with edit): a user can set staleness (the field has `min 0 / max 365` as an HTML hint only, `FlowMetricsConfigurationComponent.tsx:556-566`, so a larger value can be typed), edit forecast-filter and blocked rule sets, and cycle times. So a refused value CAN be entered there. After: the create is refused with the same 400 text the edit shows. How that form shows a failed save is the edit form's existing path (`useModifySettings`, status "error"); I did not trace the new-unit autosave branch to the pixel, so the implementation slice must check it and report how the message appears. Clone case: copying a unit whose rule set names a field the chosen connection lacks was stored silently; it is now refused with the rule-set message.
- Loading/failure look: unchanged components; no new screen, so the loading/failure question has nothing to add.
- API/CLI/MCP: same 400 body shapes as update. `lighthouse-clients` `createTeam`/`createPortfolio` (`packages/client/src/index.ts:2412,2547`) forward an untyped payload and return the API result as is, with no defaulting of staleness, rule sets or cycle times and no client-side range check, so a caller that sent a bad value now gets an error result where it got a created unit. A caller that omits the settings is unaffected. Clients docs name none of these fields (search of `docs`, `skills`, `packages`: only metrics wording files mention staleness).

Question for the maintainer (UI): Should the create wizard also show a message when its create is refused (add a catch in `handleCreate`)? Options: (a) no, the wizard cannot send a refused value; consequence: the rare 400/403 stays a silent failure as today. (b) yes, in this story; consequence: a frontend slice, a sketch to review, more files. (c) yes, as its own small Story. Recommendation: (a) now, and (c) as follow-up, because it fixes an existing gap beyond this story's scope.

## 7. Questions only the maintainer can answer

1. Callers: creates with an out-of-range staleness or an invalid rule set were accepted before and now get 400. Accept this as intended (it is the Story), or announce it? Options: no note (Lighthouse-Clients callers get the same message as on edit); a clients/changelog line. Recommendation: no note at finalize (project rule: no release notes at finalize); the 400 text is self-explaining.
2. Wizard error display: question in section 6.
3. Free tier: create keeps the sent cycle-time definitions while update drops them; Portfolio update runs no refinement, throughput or cycle-time check at all. Leave both (outside "create = update")? Recommendation: leave, report as two follow-up candidates, since each changes what update does and #6782 will move those checks anyway.

Engineering decisions made here: shared sequence by extract-method, no new interface; keep update's order (a request with two defects now reports the same first defect on create and update); `/validate` endpoints unchanged; a unit that omits a setting (null, empty, 0) stays accepted.

## 8. Other checklist lines

- RBAC: N/A, because the guards (`CanCreateTeam`, `CanCreatePortfolio`) and who may create are unchanged.
- Lighthouse-Clients (CLI/MCP): no code change, because the payload is forwarded untouched; behaviour change as in section 6; no clients docs name these settings.
- Website: N/A, because nothing marketed changes.
- Docs: N/A unless `docs/` says create is more permissive than edit (none found for staleness/rule sets); at finalize update the ADR-291 paragraph (lines ~123-127) as done. No release notes at finalize.
- Demo data: N/A, because it adds units through the store, not the create actions, and its values are in range (`DemoDataFactory.cs:36,55`).
- Usage-data event: N/A, because no feature use is added; `TeamCreated` is reported after a successful create and keeps its meaning.
- Context map (ADR-270): no new context, term or event; N/A.
