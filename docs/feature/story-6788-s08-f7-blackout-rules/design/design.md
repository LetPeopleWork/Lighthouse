# #6788 S08-F7 Blackout rules move into their entities

## 1. What it changes
`BlackoutPeriod` and `RecurringBlackoutRule` refuse an invalid date range or recurrence when they are built or changed, so the
two application services stop checking. Behaviour-free: same HTTP status, same message text, same order of checks, no schema,
route or DTO change. Stays: `WeeklyRecurrence` (static, also used by Refinement), `ExpandToBlackoutDays`, the stores, the
controllers, the DTOs, the domain event `BlackoutConfigurationChanged`, the table ownership rows.

Lens (Epics 6455 / 6349): blackout calendars are instance-wide, "not specific to any Team or Portfolio"
(`RecurringBlackoutRulesController.cs:17`). Neither Epic touches them. Nothing here depends on Team/Portfolio.

## 2. Facts
Root: `Lighthouse.Backend/Lighthouse.Backend/`.

| Rule | Where | Message | Status |
|---|---|---|---|
| Period: Start <= End | `Modules/OrganisationSetup/Application/BlackoutPeriodService.cs:94-97` (`ValidateDateRange`), called at `:44` (Create) and `:63` (Update) | "Start date must be on or before end date." | 400 |
| Rule: weekdays not empty | `.../RecurringBlackoutRuleService.cs:71-74` | "Select at least one weekday for the rule to repeat on." | 400 |
| Rule: IntervalWeeks >= 1 | `.../RecurringBlackoutRuleService.cs:76-79` | "Repeat interval must be at least 1 week." | 400 |
| Rule: End >= Start (when End set) | `.../RecurringBlackoutRuleService.cs:81-84` | "End date must be on or after the start date." | 400 |

- The brief names three rule checks; there are four (End >= Start is the fourth, ADR-291 row 22 lists it).
- The two date messages differ on purpose ("on or before end date" vs "on or after the start date"). They stay as they are.
- Order today: Update validates first, then looks up the id. An invalid body for an unknown id gives 400, not 404
  (`BlackoutPeriodService.cs:63-65`, `RecurringBlackoutRuleService.cs:38-40`). The rule checks run weekday, interval, end, first failure wins.
- Status mapping: the services throw `ArgumentException`; the controllers catch it and return `BadRequest(ex.Message)`:
  `API/BlackoutPeriodsController.cs:38,58`, `API/RecurringBlackoutRulesController.cs:38,58`. `KeyNotFoundException` gives 404 and stays.
- No other place checks these rules. The frontend has its own form text (`Lighthouse.Frontend/src/pages/Settings/System/BlackoutSettings.tsx:243`), unrelated to the server messages. The DTOs (`Models/BlackoutPeriodDto.cs`, `Models/RecurringBlackoutRuleDto.cs`) carry `[JsonRequired]` only.
- Entities: `Models/BlackoutPeriod.cs` and `Models/RecurringBlackoutRule.cs` are bags of public setters. `IntervalWeeks` defaults to 1, `Weekdays` to `[]`.
- Builders in production: `RecurringBlackoutRuleDto.ToEntity` (`Models/RecurringBlackoutRuleDto.cs:53-62`), `BlackoutPeriodService.Create` (`:46`), `ExpandToBlackoutDays` (`Modules/OrganisationSetup/Domain/RecurringBlackoutRuleExtensions.cs:22`, one-day periods, always valid). Mutators: `BlackoutPeriodService.Update` (`:67-69`), `RecurringBlackoutRuleService.Update` (`:43-47`).
- EF: `Data/LighthouseAppContext.cs:675-702`. Plain columns, `Weekdays` is a `List<DayOfWeek>` with a JSON `ValueConverter` and `ValueComparer` (`:685-702`).
- Stored rows that break the rule can exist (written before the check, or by a restore). `ExpandToBlackoutDays` already guards empty weekdays and `End < Start` (returns nothing). A stored `IntervalWeeks` of 0 would divide by zero in `WeeklyRecurrence.cs:18` when a weekday matches. That is today's behaviour, not changed here; see question 1.
- Tests touching the two types with `new ...{}`: about 28 files, roughly 100 sites. Most are in `TeamMetricsServiceTests.cs` (13), `BlackoutDaysExtensionsTest.cs` (21), `RecurringBlackoutRuleExtensionsTest.cs` (16), `BlackoutPeriodServiceTest.cs` (11), `BlackoutStoresParityOnBothProvidersTests.cs` (8, container).
- Refusal tests exist at the service and controller port: `Modules/OrganisationSetup/Application/BlackoutPeriodServiceTest.cs`, `RecurringBlackoutRuleServiceTest.cs`, `API/BlackoutPeriodsControllerTest.cs`, `API/RecurringBlackoutRulesControllerTest.cs`, `Integration/RecurringBlackoutRulesLifecycleIntegrationTest.cs`.
- Overlap with Story 6384 (S10): it edits `TeamControllerTest`, `TeamsControllerTest`, `TeamMetricsControllerTest`, `TeamMetricsServiceTests`, `ForecastControllerTest`, `Refinement*Test`, `FeatureDtoTest`, `BlackoutForecastShiftTestBase`, `BlackoutStoresParityOnBothProvidersTests` (SmallTablePorts) as they appear in its working tree today; all of them hold `new BlackoutPeriod` sites. Production files of 6384 do not touch the two entities. `TableOwnership.cs:34-35` and `KernelCatalogue.cs:142,315` list both entities; this story leaves those rows alone.

## 3. Design
Namespace stays `Lighthouse.Backend.Models` (the entities keep their place; moving them is the kernel work of another story, `KernelCatalogue.cs:142,315`). Context: Organisation set-up. No new type, no new file.

**`BlackoutPeriod` (changed).** Public constructor `(DateOnly start, DateOnly end, string description)` refuses `start > end` with the same `ArgumentException` and message. A private parameterless constructor stays for EF. `Start`, `End`, `Description` get private setters at the end (slice 3). Change method `Become(BlackoutPeriod replacement)` copies the three values.
**`RecurringBlackoutRule` (changed).** Public constructor `(IEnumerable<DayOfWeek> weekdays, int intervalWeeks, DateOnly start, DateOnly? end, string description)` refuses in the order weekday, interval, end, same messages. Private parameterless constructor for EF. Private setters at the end. `Become(RecurringBlackoutRule replacement)` copies the values (new list copy).
**Services (changed).** They keep orchestration only: build the replacement first (so Update keeps "400 before 404"), then find, then `Become`, save, publish. `ValidateDateRange` and `Validate` go. `RecurringBlackoutRuleDto.ToEntity` calls the constructor.
**Refusal path.** Constructors throw `ArgumentException`; the existing `catch (ArgumentException)` in both controllers returns 400 with the message. No controller change.
**Stored rows.** EF materialises through the private parameterless constructor and private setters, so a stored row that breaks a rule still loads. No test or load path refuses it. Same as today.
**EF check.** Private setters, one private ctor, no new property, no owned type: the model snapshot does not change, so no migration. A test (slice 3) builds the model through `LighthouseAppContext` and asserts the two entity types keep the same column names and types. JSON out: the GET and POST responses serialise the public getters, shape unchanged; no test or client deserialises into `BlackoutPeriod` (grep shows none).
**Known open bypass.** `Weekdays` stays `List<DayOfWeek>` because of the converter, so a caller could still `Add` to it after build. We do not hide it; same as the code today. Changing the carrier would touch the EF mapping.

Patterns chosen: constructor that refuses (precedent: `OrganisationStructure.cs:21`), replace-by-copy `Become`, EF private parameterless ctor. Rejected: a shared `DateRange` value object (the two messages differ, an owned/complex type risks column naming and changes nothing for the rule); a new `WeeklyRecurrence` value object (name clashes with the static class Refinement uses, no second consumer needs the state); `Result`/`Try` return (the controllers already map the exception, ADR-291 keeps that); a validator class (that is the thing we remove).

## 4. Slices (3, each releasable alone)
1. **BlackoutPeriod refuses.** Constructor, `Become`, service Create/Update delegate, `ExpandToBlackoutDays` uses the ctor. About 5 production + 3 test files. `standard`. Oracle: unit test on the entity ("Start after End is refused with the message", "same day is accepted"), plus the existing service and controller refusal tests stay green and unchanged. RED today: the entity test (no constructor yet, so the crafter adds an empty stub first so RED is the assertion, not the compile). Falsifier: change `>` to `>=` and the same-day case fails.
2. **RecurringBlackoutRule refuses.** Same for the rule: constructor with the four checks in order, `Become`, DTO `ToEntity`, service. About 4 production + 3 test files. `standard`. Oracle: entity tests for each of the four refusals with its message, order test (empty weekdays and interval 0 together gives the weekday message), valid build; service/controller tests unchanged. RED as in slice 1. Falsifier: swap two checks and the order test fails.
3. **Close the bypass.** Private setters on both entities; migrate the `new ...{}` sites in about 25 test files to the constructors (mechanical); add the model-shape check. `standard`. Oracle: a fast-lane test that `Start`, `End`, `IntervalWeeks`, `Weekdays` have no public setter (RED today, it fails), plus a test that a row loaded with `Start > End` and with `IntervalWeeks = 0` via the in-process SQLite harness still loads, plus the column-shape check. Falsifier: re-add a public setter and the first test fails.

## 5. Shared files
This story edits: `Models/BlackoutPeriod.cs`, `Models/RecurringBlackoutRule.cs`, `Models/RecurringBlackoutRuleDto.cs`, both services in `Modules/OrganisationSetup/Application/`, `Modules/OrganisationSetup/Domain/RecurringBlackoutRuleExtensions.cs`, the two service tests, the two entity tests (new test files under `Tests/Models/`), and in slice 3 the test files listed above that contain `new BlackoutPeriod`/`new RecurringBlackoutRule`.
No ratchet, catalogue or module list is edited: no type is added, moved or renamed (`KernelCatalogue.cs`, `OrganisationSetupMembership.cs`, `ModelsPatternRoles.cs`, `TableOwnership.cs`, `HostUsersStillToMove` stay as they are).
Clash risk: slice 3 shares test files with the working tree of 6384 (`TeamMetricsServiceTests.cs`, `TeamControllerTest.cs`, `TeamsControllerTest.cs`, `TeamMetricsControllerTest.cs`, `ForecastControllerTest.cs`, `FeatureDtoTest.cs`, `BlackoutForecastShiftTestBase.cs`, `BlackoutStoresParityOnBothProvidersTests.cs`, `Refinement*Test.cs`). Run slice 3 after 6384 finishes; slices 1 and 2 can run in parallel with it.

## 6. UI
None. Same 400 body text and status on `POST/PUT /api/v1/blackout-periods` and `/recurring-blackout-rules`; the web form text, CLI and MCP see no change.

## 7. Questions for the maintainer
1. A stored recurring rule with `IntervalWeeks = 0` crashes the expansion when a weekday matches (existing behaviour, never reached through the API). Out of scope here. Do you want a separate small fix (treat as not matching), or leave it? Recommendation: leave it; no row is known to exist. (Not blocking.)
Engineering choices decided: no shared `DateRange`; constructor plus `Become`; no `WeeklyRecurrence` value object; setters closed in the last slice so the earlier slices stay small.

## 8. Checklist lines
- RBAC: N/A, because the controllers and guards are untouched.
- Lighthouse-Clients (CLI/MCP): N/A, because the wire shape, status and message are unchanged.
- Website: N/A, because nothing user-visible changes.
- Docs: update ADR-291 rows 21-22 and the F7 line to "done" at finalize; no user docs change.
- Demo data: N/A, because no stored value changes.
- Usage-data event: N/A, because no user-facing capability is added.
