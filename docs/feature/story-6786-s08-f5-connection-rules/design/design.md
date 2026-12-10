# Story #6786 S08-F5: write-back mapping rule onto the connection; connection-in-use policy

Prepared 2026-12-10, reading only (no build, no test run; not run = marked so below). Paths are under `Lighthouse.Backend/Lighthouse.Backend/` (prod) or `Lighthouse.Backend/Lighthouse.Backend.Tests/` (tests).

## 1. What it changes

The rule "a write-back mapping is complete and unique" moves from a static helper in `API/Helpers` onto the connection, which already holds both lists, and the two connection controllers just ask the connection. The rule "a connection a unit uses cannot be deleted" becomes a named `ConnectionInUsePolicy` in Tracker integration that reads usage through Organisation set-up's `IUnitReader` port; the delete action asks it. Stays as is: every status code, every message, the order of the checks, the DTOs, routes, schema, and the license/concurrency/defaults checks in the controllers.

## 2. Facts

**Write-back rule, today**
- One implementation: `API/Helpers/WriteBackMappingValidator.cs:14-60` (`Validate(List<WriteBackMappingDefinition>)` returns `WriteBackMappingValidationResult` with `Errors`, same file `:105-115`).
- Two callers, both `BadRequest(mappingValidation.Errors)` (HTTP 400, body = JSON array of strings): `API/WorkTrackingSystemConnectionsController.cs:104-108` (create, after `CreateConnectionFromDto`, before the license checks `:110-118`) and `API/WorkTrackingSystemConnectionController.cs:139-143` (update, after defaults are applied, before `HasLicenseFor` `:145`). `POST validate` (`ConnectionsController.cs:127`) does NOT run it. That asymmetry stays.
- Messages (exact, `Validator.cs`):
  - `The write-back mapping targets an unknown additional field (id: {id}).` when `AdditionalFieldDefinitionId < 0` and no field object (`:21-24`)
  - `An additional field is required for every write-back mapping.` when no target at all (`:25-28`)
  - `DateFormat is required when TargetValueType is FormattedText for forecast sources (field id: '{id}').` and `DateFormat '{f}' is not a date format .NET understands (field id: '{id}').` (`:30-41`, only for the date-writing sources `WriteBackValueSources.Completion + Start`, `:13`)
  - `Duplicate additional field ({id: N | new field: 'ref'}) found for the same scope. Each mapping must target a unique field per scope.` (`:44-55`)
- "Unknown field" today means only the unresolved negative placeholder id from the settings screen, not "not a field of this connection". Placeholder handling lives in `API/Helpers/NewAdditionalFieldTargets.cs:12-60`. A positive id naming another connection's field is not caught. I keep that: a stricter rule would be a behaviour change.
- Lists on the connection: `Models/WorkTrackingSystemConnection.cs:21,23` (public `List<>`, `{ get; } = []`); mapping entity `Models/WriteBack/WriteBackMappingDefinition.cs` (cascade `Data/LighthouseAppContext.cs:542-545`). EF maps the lists; the rule runs only at save, never on load.
- Tests: `API/Helpers/WriteBackMappingValidatorTest.cs` (19 cases, 450 lines, pure), controller-level cases in `API/WriteBack/WorkTrackingSystemConnectionControllerWriteBackTest.cs:197-304` (assert only `BadRequestObjectResult`, not the text). The create path has no test of the rule.
- Ratchet: `Architecture/WriteBackMembership.cs:43` lists `API.Helpers.WriteBackMappingValidator` as a staying neighbour ("a driving adapter"). A stale entry fails that test.
- Other mentions: `docs/product/architecture/brief.md:8567` (reuse table row), ADR-291 rows 17, 20 and slice table row 6 (`:153,156,312`), ADR-270 glossary "Connection in use" (`:878`).

**Connection-in-use, today**
- `API/WorkTrackingSystemConnectionController.cs:161-177`: `Exists` false gives 404; then `unitReader.AnyOnConnection(id)` true gives `Conflict("Cannot delete this connection because it is currently used by one or more teams or portfolios.")` (409, string body); else `connectionStore.Remove(id)` + `SaveChanges()`, `Ok()`. `IUnitReader` is injected only for this one call (`:29,168`).
- `IUnitReader.AnyOnConnection`: `Modules/OrganisationSetup/Contracts/IUnitReader.cs:38`, `Adapters/Persistence/UnitReader.cs:28-29` (teams OR portfolios, untracked read).
- Related but separate: `Modules/OrganisationSetup/Application/Connections/WorkTrackingSystemConnectionUsage.cs` gives counts per connection for the list DTO. It is display data, not the delete rule. Leave it.
- Tests: `API/WorkTrackingSystemConnectionControllerTest.cs:222-262` (team and portfolio cases assert 409 and `Remove` never called, not the message).
- Two test files construct the controller with `units` (`...ControllerTest.cs:842`, `WriteBack/...WriteBackTest.cs:325`).
- Module rules: Tracker integration may not reach other contexts (`Architecture/TrackerIntegrationModuleBoundariesArchUnitTest.cs:167`, list empty), but set-up's `Contracts` are left out of that rule (`:187-191`); `ConnectionHealthCadence.cs:1` already uses `OrganisationSetup.Contracts` (`IAppSettingService`). Its Domain may reach only the kernel (`:223`), so the policy cannot sit in Domain. Application callers allowed: the API (`:193`).

**The race (delete vs a unit put on the connection), as guarded today**
- It is NOT guarded beyond check-then-act. The controller reads `AnyOnConnection`, then `Remove` + `SaveChanges`, in one request scope, with no transaction, no connection concurrency-token check and no lock (`ConnectionController.cs:168-174`; `ConnectionStore.Remove` goes through `RepositoryBase.Remove` `:66-75`).
- The unit-to-connection foreign key has no explicit mapping; it is EF's convention, required, so it cascades (`feature-b-recut.md`, "What the mapping must state": "delete cascades"; no `OnDelete` for it in `LighthouseAppContext.cs`). So a unit stored between the check and the delete is removed with the connection by the database (or, if the delete commits first, the unit insert fails on the key). I did not run it; stated from the mapping and the code only.
- ADR-291 Q9 says "the store keeps the final word on races". For this rule that is false today: there is no unique index or token that does it. Same exposure on Team create: `TeamsController.cs:140` finds the connection and later saves, with nothing tying the two.
- This story keeps exactly this window: same order (404, then policy, then remove), same single read, no new step. It must not widen it, and must not claim it closes it.

**Rules in more than one place or that differ**
- The write-back rule: same code, but only create and update run it, not `validate`. Not a duplicate; keep.
- Date-format rule vs "known field" rule: one class today, both go with it. (Epic 6349 moves them together.)
- In-use: exactly one place. The delete-time rule differs from the "usage counts" read (`WorkTrackingSystemConnectionUsage`), which counts instead of asking "any".

**Shared with Story 6384 (S10 B and C), running now**
- B3 (oracle approved, scripted rename of how tests put a unit on a connection): touches `WorkTrackingSystemConnectionControllerTest.cs:225-257` (`new Team { WorkTrackingSystemConnectionId = 12 }`) and probably `UnitRepositoryDoubles.cs` (`AnswersUnitReadsFrom`). Run this story after B3 is committed, or the controller test edits clash.
- B4 changes write-back readers to take the connection as a parameter (`WriteBackTriggerService`, `ForecastUpdater`); not the validator. C3 adds a "connection as stored" read to `IConnectionReader` and removes `Team/Portfolio.WorkTrackingSystemConnection`. `UnitReader.AnyOnConnection` filters on the id column, not the navigation, so it survives C3 (check `TeamRepository.cs:72-73`: `WorkTrackingSystemConnectionId ==`). No change needed here for C.

## 3. Design

**Types**
| Type | Where | New/changed | Owns |
|---|---|---|---|
| `WriteBackMappings` | `Models/WriteBack/WriteBackMappings.cs` | new, first-class collection value over the connection's list; pure, no state of its own | The rule: target present, unknown placeholder, date format required/valid for date-writing sources, one mapping per field and scope. Method `Refusals()` returns `IReadOnlyList<string>`, messages byte-identical |
| `WorkTrackingSystemConnection.WriteBackMappingRefusals()` | `Models/WorkTrackingSystemConnection.cs` | changed, one method (not a property, so EF maps nothing new) | `=> new WriteBackMappings(WriteBackMappingDefinitions).Refusals()`; the connection answers for its own list |
| `ConnectionInUsePolicy` | `Modules/TrackerIntegration/Application/ConnectionInUsePolicy.cs` | new, scoped, `(IUnitReader)` | `string? RefusalToDelete(int connectionId)`: the 409 text when `AnyOnConnection`, else null |
| `WriteBackMappingValidator` + `WriteBackMappingValidationResult` | `API/Helpers/` | deleted | nothing |
| the two controllers | `API/` | changed | call `connection.WriteBackMappingRefusals()` at the same two places; `BadRequest(list)`; delete calls `policy.RefusalToDelete(id)`, then `Conflict(text)`; `IUnitReader` leaves the delete controller's constructor, `ConnectionInUsePolicy` joins it |

- Why a collection type and not logic inline in the connection: Epic 6349 moves the lists per connection and level; `WriteBackMappings` moves with them unchanged and holds no Team/Portfolio shape (lens of the session). The connection file stays small.
- Why Application for the policy: Domain may reach only the kernel; Contracts of set-up are allowed (precedent `ConnectionHealthCadence`). Unit usage comes through `IUnitReader`, not a repository.
- Refusal to the caller: the controller keeps the status choice (400 with the list; 409 with the text). The type returns text, never an HTTP type. Same status, same message, same body shape. Add a message assertion to the delete tests (they only check 409 today).
- Stored rows that break the rule: unaffected. The rule runs on save over the whole list, never on load or in a constructor; an old stored duplicate still blocks the next save exactly as it does today (no row is rewritten or hidden).
- EF/schema: no new mapped member (`WriteBackMappings` is built on demand, the method is not a property; no value converter, no column, no migration). Verify in craft: the model-differ test stays green.
- Patterns chosen: first-class collection (OO skill) for the rule; domain policy (ADR-291 Q9) for the cross-aggregate rule. Rejected: (a) encapsulating the public `List` behind `AddMapping` (touches EF, the DTO mapper, 6 readers, and 6349 deletes it; over-build); (b) throw-on-invalid in the connection setters (changes when and how the 400 is built, and the placeholder dance in `NewAdditionalFieldTargets` needs the invalid state to exist until the save); (c) a domain event or specification framework; (d) putting the policy in set-up (the rule belongs to the connection's context; set-up only answers usage); (e) closing the race with a transaction, token or new index (schema/behaviour change, see Q1); (f) a stricter "field belongs to this connection" check (behaviour change).
- Paradigm: object-oriented, as the repo states.
- Test substrate: NUnit, in-memory only, no web host; `dotnet test --filter` on the new test classes, plus `Test-Fast.ps1`.

## 4. Slices (2, in this order; each releasable alone)

| # | Delivers | Prod files | Test files | Rigor |
|---|---|---|---|---|
| 1 | Write-back rule on the connection: `WriteBackMappings`, `WriteBackMappingRefusals()`, both controllers call it, validator and result class deleted | 5 (2 new/changed model files, 2 controllers, 1 delete) | 3 (validator test moved and renamed to `WriteBackMappingsTest`, ratchet line removed, one create-path controller test added) | standard |
| 2 | `ConnectionInUsePolicy`, registered, delete action uses it | 3 (policy, `TrackerIntegrationModule.cs`, controller) | 4 (new policy test, the two controller-test constructors, the delete tests get a message assertion) | standard |

Public oracle per slice (the controller action is the public port; no host needed):
1. Check: `UpdateConnection` and `CreateNewWorkTrackingSystemConnectionAsync` with a mapping of each of the five refusal kinds return `BadRequestObjectResult` whose value holds the exact message text; a valid set saves. RED today: no test pins the text, and the new `WorkTrackingSystemConnection.WriteBackMappingRefusals()` does not exist, so the model-level test (same 19 cases, asked of the connection, not of the helper) does not compile. Falsifier: change a message or drop the duplicate check; the test names it. Also assert the create path refuses (no test today).
2. Check: `ConnectionInUsePolicy` over a double of `IUnitReader`: team-only, portfolio-only, none; the controller returns 409 with the exact text and never calls `Remove`; 404 comes before the policy is asked. RED today: type missing. Falsifier: flip `AnyOnConnection` to "none" and the 409 case fails.
Do not add a race test: nothing guards it; a test would fail today or pin a defect (see Q1).

## 5. Shared files (exact list)
- Slice 1: `Models/WorkTrackingSystemConnection.cs`; `API/WorkTrackingSystemConnectionController.cs`; `API/WorkTrackingSystemConnectionsController.cs`; `Architecture/WriteBackMembership.cs` (ratchet list, remove the line at `:43`); `docs/product/architecture/adr-291-aggregates-and-invariants-per-context.md` (rows 17, 20, slice row 6); `docs/product/architecture/brief.md:8567` (row removed or changed; file is over 512 KB, use targeted search).
- Slice 2: `Modules/TrackerIntegration/TrackerIntegrationModule.cs` (DI line); `API/WorkTrackingSystemConnectionController.cs` (shared with slice 1: run in order); `API/WorkTrackingSystemConnectionControllerTest.cs` and `API/WriteBack/WorkTrackingSystemConnectionControllerWriteBackTest.cs` (constructor lines `:842`, `:325`); `ARCHITECTURE.md`/ADR-270 glossary only if the "Connection in use" row needs the policy name.
- Not edited unless the arch test says otherwise: `Architecture/TrackerIntegrationModuleBoundariesArchUnitTest.cs` (its other-context list stays empty; set-up Contracts are outside it, to be confirmed by running it, not run here).
- Clash with Story 6384: `WorkTrackingSystemConnectionControllerTest.cs` (B3 rename) and `TestHelpers/UnitRepositoryDoubles.cs`; do not run in parallel with B3, parallel with B4/C is fine for the prod files above. S08-F1/F2/F3 do not touch these files except the ADR-291 slice table (one line each, merge by hand).

## 6. UI
None. No route, DTO, text or status changes; the web UI shows the same 400 list and the same 409 text; CLI and MCP get the same bodies. Loading/failure looks are unaffected.

## 7. Questions for the maintainer
1. The delete-versus-new-unit window is unguarded today and the cascade would remove a unit stored in it (see Facts). Recommendation: do not change it here (this story is behaviour-free); open a separate Bug for it. Options: (a) separate Bug (recommended; it needs a design: a transaction with a re-check, or a connection row lock); (b) fix it in slice 2 (changes behaviour, adds a test and a write path); (c) leave it unrecorded. Consequence of (c): ADR-291's "the store keeps the final word on races" stays untrue for this rule. I will correct that sentence in ADR-291 in slice 1 either way.
Engineering choices decided, no question: first-class collection over encapsulating the list; policy in Application; messages and "unknown field" meaning unchanged; two slices.

## 8. Other checks
- RBAC: N/A, because both routes keep `RbacGuard(SystemAdmin)` and no permission changes.
- Lighthouse-Clients (CLI/MCP): N/A, because the API contract and refusal bodies are byte-identical.
- Website: N/A, because nothing a user sees changes.
- Docs (user docs, screenshots, demo data): N/A, because behaviour-free. Architecture docs: yes (ADR-291 rows 17/20, brief.md row `:8567`, ADR-270 glossary if it names the rule, and the race sentence in ADR-291).
- Usage-data event: N/A, because no feature a user would use is added.
- Context map: N/A for new terms; `ConnectionInUsePolicy` is already named in ADR-270 and ADR-291, and the edge Tracker integration to set-up Contracts already exists (`ConnectionHealthCadence`).
