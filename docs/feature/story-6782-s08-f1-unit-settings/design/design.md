# Story #6782 S08-F1: Unit settings become value objects (smaller than ADR-291 rows 8 to 12)

Prepared 2026-12-11. Documents only; nothing in the repo was touched. Lines are `Lighthouse.Backend/Lighthouse.Backend/...`, read in /storage/repos/Lighthouse on HEAD 6780552a1.

## 1. What it changes

Three Team/Portfolio setting rules move from `API/Helpers` into the model: the staleness thresholds, the state mappings and the cycle-time definitions. Each becomes a value object (`StalenessThresholds`, `StateMappings`, `CycleTimeDefinitions`) that refuses a bad value when it is built; the unit takes only that value. The helper classes go. The caller sees the same 400 with the same body.
**Recommended to drop from this Story** (reasons in section 3): row 10 (rule sets) and the throughput window of row 8. They stay as they are. This is a smaller Story than the ADR table; the ADR cells are amended at finalize.
Stays: every route, status, message, body shape, DTO, JSON shape and column; the order of the checks; the connection-bound, license, 404 and 403 answers; `OwnerSettingRefusals`; `RuleSetValidation`; `ThroughputHistoryValidator`.

## 2. Facts (checked today)

**The order, per route.** Each line is one check; the body shape is in brackets.
- Create Team `TeamsController.cs:104-163`: baseline `:106-114` [text] -> `TeamSettingsChecks.RefusalOf` `:123` -> CSV 403 `:131-146` -> Feature WIP 400 `:149`.
- Edit Team `TeamController.cs:112-153`: baseline `:114-122` -> checks `:126` (with the stored Team, which may be null) -> 404 `:132` only after the checks.
- `TeamSettingsChecks.cs:22-71`, in this order: state mappings [LIST of texts] -> refinement [LIST] -> throughput history [text; skipped when the Team is not stored] -> staleness [text] -> `OwnerSettingRefusals` [ProblemDetails with a code] -> rule sets [text] -> cycle times [LIST; only with a premium license].
- Create/edit Portfolio `PortfoliosController.cs:98-119`, `PortfolioController.cs:104-119`; `PortfolioSettingsChecks.cs:17-42`: baseline -> state mappings [LIST] -> staleness [text] -> blocked rule set [text] -> `OwnerSettingRefusals`. A Portfolio has no refinement, throughput or cycle-time check (not added: that would change behaviour).
- `POST Teams/validate` `TeamsController.cs:168-205`: connection 404 -> refinement only [LIST] -> `OwnerSettingRefusals`. No mapping, staleness or cycle-time check there.
- Staleness: `API/Helpers/StalenessThresholdValidator.cs:5-22` (0 to 365; time-in-state first, then blocked; two fixed texts). Held as two `int` columns on the base `Models/WorkTrackingSystemOptionsOwner.cs:91-93`, overridden in `Team.cs:27-29` and `Portfolio.cs:69-71`; read by `Models/Staleness/StalenessPolicy.cs:26` (`For(owner)`). Written by `API/Helpers/TeamExtensions.cs:82-83`, `PortfolioExtensions.cs:36-37`, and `Factories/DemoDataFactory.cs:36, 55` (value 5).
- State mappings: `StateMappingValidator.cs:12-30` (`ValidateSettings`) collects every error in one list, in this order: `Validate` (name required, at least one state, duplicate names, a state in two mappings; `:32-62`), shadowing, chain, category, wait states. The last four judge against the lists and wait states sent in the same save and forgive what the stored unit already held (`IsChanged :107-110`, `WasListed :73`). Written by `TeamExtensions.cs:121-130`, `PortfolioExtensions.cs:89`; column through `LighthouseAppContext.cs:732-738` (JSON converter).
- Cycle times: `CycleTimeDefinitionValidator.cs:10-30`: name required and end after start (only definitions that changed, by id and boundaries, against the stored ones, and judged against the lists sent), then duplicate names. Written `TeamExtensions.cs:132-146`; non-premium saves replace the sent list with the stored one first (`TeamController.cs:159-164`). Converter `LighthouseAppContext.cs:756-762`.
- Rule sets cannot be a value: `RuleSetValidation.cs:20-34, 63-82` asks `IBlockedItemService` and `IForecastFilterRuleService` whether every field key exists on this unit's connection. That is a fact about the connection, not about the value.
- Throughput: `ThroughputHistoryValidator.cs:9-20` is one comparison (`UseFixedDates || history > 0`, forgiving the stored value). The unit's value already lives in Forecasting: `Modules/Forecasting/Domain/LeafCapacity.cs:22, 58`.
- Who else writes these settings: only the four controllers through the two `*Extensions`, plus `DemoDataFactory`. Grep for `StateMappings =`, `CycleTimeDefinitions =`, `StalenessThresholdDays` in the module tree found no import, restore or sync writer (`CategoryListNormalisationSeeder.cs:63` only reads).
- Stored rows: a stored Team can hold staleness outside 0 to 365, a mapping the rules now refuse, an unordered cycle-time definition. Edits forgive an unchanged stored mapping or definition today, but refuse a stored staleness outside the range on every save; all of them must still load, list and chart. The two day columns stay the only source of the stored staleness: the `Staleness` read member is built from them.
- Shared exception pair: `InvalidValueException` and its filter are not in the repo yet (grep, no file). Story #6784 designs them with a plain-string 400 body.
- Pinned by tests: `Tests/API/Helpers/{StateMappingValidatorTest, StateMappingValidatorRawListsTest, StateMappingValidatorWaitStatesTest, StateMappingRuleCasesTest, CycleTimeDefinitionValidatorTest}.cs`; controller tests `API/{Team,Teams,Portfolio,Portfolios}ControllerTest.cs`. A staleness-specific test file: none found (grep `StalenessThresholdValidator` in the tests dir).

## 3. Design

**Decision 1: the order of refusals.** A throwing value changes the winner only if it is built at another place than its check stood. So `TeamSettingsChecks` and `PortfolioSettingsChecks` stay as the one place that decides the order, but each step becomes "build the value" (an exception) or "ask the connection policy" (an `ObjectResult`), in the same sequence. Per route:
- Team create and edit: baseline (unchanged, #6783) -> `StateMappings.Taking` -> refinement (unchanged here) -> throughput (unchanged) -> `StalenessThresholds.Taking` -> `OwnerSettingRefusals` -> rule sets (unchanged) -> `CycleTimeDefinitions.Taking` (premium only). The owner and rule-set policies sit between value steps, so no single "build all" call is possible: that is why the sequencer helper stays and cannot go.
- Portfolio: baseline -> `StateMappings.Taking` -> `StalenessThresholds.Taking` -> blocked rule set -> `OwnerSettingRefusals`.
- `validate`: unchanged (none of the three is checked there).
- Several errors in one list: `StateMappings.Taking` and `CycleTimeDefinitions.Taking` collect every error in today's order and throw once (`InvalidValuesException`, body = the list); they do not throw at the first. This keeps the list byte for byte, including a mapping error that today appears next to a shadowing error.
- The edit of an unknown Team: the stored unit is null, nothing is forgiven, the 404 still follows the checks, exactly as today.

**Decision 2: what is the value's and what is not.**
| Rule | Verdict |
|---|---|
| 0 to 365 days, two fields | Value (`StalenessThresholds`: both fields, one build, two texts in today's order). Worth it: ADR-270 (line 830) lists staleness as a connection default with a local override, and Epic 6349 will want one rule for both layers instead of a third copy |
| Mapping name, states, duplicates | Value |
| Shadowing, chain, category, wait-state rules | Compare with the lists sent in the same save and with the stored unit. They stay in the same factory `StateMappings.Taking(sent, lists, waitStates, held)` where `held` is the stored unit's mappings, lists and waits (null on create). It is a named input, not hidden state. `Stored(list)` is the lenient loader |
| Cycle-time name and duplicate names | Value |
| End after start | Needs the lists as sent and forgives the stored list: same factory shape, `held` = the stored definitions. Whether it runs at all (premium) stays the sequencer's decision |
| Rule sets (row 10) | Not a value. Stay `RuleSetValidation` (policy over the connection). **Drop** |
| Throughput window (row 8) | One comparison, Team only, the value is in Forecasting and `LeafCapacity.Team` waits for Epic 6455. A new type there would be redone by 6455, and the refusal's place in the order (3rd) forbids moving it into the capacity staging (which answers after the 404). **Drop** |
Cannot go: `RuleSetValidation`, `OwnerSettingRefusals`, `ThroughputHistoryValidator`, and the two sequencer helpers. Go: `StalenessThresholdValidator`, `StateMappingValidator`, `CycleTimeDefinitionValidator` (their cases move to value tests).

**Types.** New, `Lighthouse.Backend.Models`: `StalenessThresholds`, `StateMappings`, `CycleTimeDefinitions` (each a sealed record with private ctor, `Taking(...)` that refuses, `Stored(...)` that never refuses); `InvalidValuesException` (list body) beside the single-text `InvalidValueException`. Changed: the base unit gets `TakeStaleness(StalenessThresholds)`, `TakeStateMappings(StateMappings)`, `TakeCycleTimes(CycleTimeDefinitions)` and read members `Staleness`, `Mappings`, `CycleTimes` built with `Stored`; `StalenessPolicy.For(owner)` reads `owner.Staleness`; `TeamExtensions`/`PortfolioExtensions` take the built values. New small record `TeamSettingsBuilt`/`PortfolioSettingsBuilt` returned by the sequencer with the refusal as the other outcome, so the unit takes what was checked and nothing is built twice. Gone: the three validators and `StalenessThresholdValidator` constants. Paradigm: object-oriented. Formal checking: N/A (stateless total refusals, no state machine or concurrency); property tests over generated mapping lists cover the order and the forgiveness laws.
**Stored rows and EF.** Columns, converters and DTOs unchanged; the values are not mapped. Loading builds nothing that refuses (`Stored`). No migration.
**Rejected:** a result type (leaves an `if` in four controllers); one "UnitSettings" super value (bakes in today's shape; ADR S07c reason); mapping the values with EF (would throw on a stored bad row).

## 4. Slices

| # | Slice | Rigor | Oracle idea (fast lane) | RED today | Falsifier |
|---|---|---|---|---|---|
| 1 | `StalenessThresholds` + `InvalidValueException`/filter (if #6784 is not built) + the built-values carrier | standard | PUT Team/Portfolio, create both: 366, -1, blocked 366 give today's two texts; time-in-state wins when both bad; mapping error still wins over staleness; stored 400 days still loads and `StalenessPolicy` reads it | no value type, no refusal below the controller | build staleness before the mapping step: a body with both errors answers the staleness text |
| 2 | `StateMappings` (Team + Portfolio) | standard | Today's cases of the four validator test files through the controllers: one list with all errors in order; unchanged stored mapping saves; create of unknown team 404 after the check | same | throw at the first error: a body with a duplicate name and a shadowing shows one line |
| 3 | `CycleTimeDefinitions` (Team, premium only) | standard | End-before-start 400 list; free license ignores the sent list and answers 200; unchanged stored definition saves; duplicates listed after the order errors | same | build it before `OwnerSettingRefusals` |
At most 3 slices; each releasable alone.

## 5. Shared files and lists

`Architecture/KernelCatalogue.cs` (a `CatalogueRow.Owned` per new Models type, as `StateCategoryLists` at `:380`, owner OrganisationSetup), `ModelsPatternRoles.cs`, the Organisation set-up pattern roles/membership list that names its Models types (verify with `dotnet build` and the arch tests, not run here), `Program.cs` filter registration (only if #6784 is not built; whichever Story lands first owns `InvalidValueException`, `InvalidValuesException` and the filter, and tells #6784). `TableOwnership`: not touched (no table). Production: the four controllers' helpers, `Models/WorkTrackingSystemOptionsOwner.cs`, `StalenessPolicy.cs`, two `*Extensions`, `DemoDataFactory.cs` (no change if setters stay public). Do not run beside #6783: both edit `TeamSettingsChecks.cs`.

## 6. UI

None. Same codes and texts; the settings page shows the 400 body as today.

## 7. Questions for the maintainer

1. Drop row 10 and the throughput window from this Story (recommended: neither is a value, section 3)? If you want them, each is its own slice: the throughput one only after Epic 6455. Engineering choices decided by me: collect-then-throw for lists; sequencer stays; `held` as the forgiveness input.

## 8. Checklist lines

- RBAC: N/A, no scope or permission change. Clients (CLI/MCP): N/A, same API. Website: N/A.
- Docs: ADR-291 rows 8 to 12 amended at finalize (rows 10 and the throughput half of 8: "stays a policy" with the reason); `ARCHITECTURE.md` §4 line for unit settings; no user docs.
- Demo data: unchanged (staleness 5 passes). Usage-data event: N/A, no feature a user can start.
- Context map (ADR-270): Organisation set-up only; no new term, edge or event.
