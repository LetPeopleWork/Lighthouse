# Story #6784 S08-F3: Delivery rules move onto the Delivery, its rule set and its note

Prepared 2026-12-10. Documents only; nothing in the repo was touched. Lines are `Lighthouse.Backend/Lighthouse.Backend/...`, read on HEAD 7ba9f1b22.

## 1. What it changes

Three checks that only the controllers make today move into the model: a source-bound Delivery names its source, a rule selection has at least one condition, a note has text. Three small values refuse the bad input when they are built (`DeliverySource`, `DeliveryRuleSet`, `DeliveryNoteText`), and the Delivery and the note accept only those values. The controller `if`s go; a refusal reaches the caller as the same HTTP 400 with the same message text.
Stays as it is: no schema, route or DTO change; the name-required, future-date, license, 404, 503 and 409 checks; how a stored Delivery or note is read and shown; the free-tier cap; the S13/S10 work on Feature ids and the portfolio reference.

## 2. Facts

**Where each rule lives today**

| Rule | Place | Status, message (exact) |
|---|---|---|
| Source-bound names its source | `API/DeliveriesController.cs:609-614` (`VerifyClientSuppliedFields`, `string.IsNullOrEmpty` on key and reference; whitespace passes) | 400 `A source-bound delivery must name the source it follows` |
| same, in the aggregate | `Models/Delivery.cs:159-175` `BindToSource` (`ArgumentException.ThrowIfNullOrEmpty`) | would be a 500; the controller check is what keeps it a 400 |
| Rules need one condition | `DeliveriesController.cs:748-751` (`CheckRuleBasedDeliveryPrerequisites`, after the license check) | 400 `At least one rule condition is required for rule-based selection` |
| Note needs text | `API/DeliveryNotesController.cs:60-64` (add), `:107-111` (update); `Trim()` first, so whitespace counts as empty | 400 `A note needs some text.` |

**Callers and order (the order is part of the behaviour)**
- Create (`DeliveriesController.cs:141-181`): `VerifyClientSuppliedFields` (source check, else name, else date) -> `VerifyDeliveryRequest` (license 403, then empty rules 400, else free-tier cap 403) -> portfolio 404 -> `ResolveBoundSource` (404/400/503) -> `NewDelivery` -> `ApplyFeatureSelection`.
- Update (`:185-241`): enum check 400 -> unless releasing from a source, `VerifyClientSuppliedFields` -> license 403 / empty rules 400 -> `ResolveSourceForUpdate` -> `ApplyModeTransition` (`Unbind` mutates before any save).
- Notes add (`DeliveryNotesController.cs:50-81`): scope -> archived 409 -> text 400 -> `CurrentAuthorAsync` (GetOrCreate, writes a profile) -> add. Update: scope -> 409 -> note 404 -> `MayModify` 403 -> text 400. So the text must be judged before the profile lookup on add, and after the 403 on update.
- Rule set is built at `DeliveriesController.cs:661-675` (mode normalised to and/or, version 1) and handed to `Delivery.SelectFeaturesByRule(string json, int version)` (`Delivery.cs:142`); the other caller is `Platform/DemoData/DemoDataService.cs:188, 207`.
- Mode normalisation exists twice: `DeliveriesController.cs:661-663` and `DeliveryRulesController.cs:95-99`.

**Duplicates and differences**
- Name required: controller `:616-618` `Name is required` (400) and ctor `Delivery.cs:20-23` `Name cannot be null or empty`. `Rename` (`:111`) checks nothing. Out of scope (row 1 of the ADR says "—"); the controller check must stay, or a blank name becomes a 500.
- Empty rule set is legal elsewhere: `WorkItemRuleSet` (`Models/WorkItemRules/WorkItemRuleSet.cs`) is shared by blocked rules, forecast filter, refinement `Ready`. Only the Delivery refuses empty. So the refusal belongs on a Delivery value, not on `WorkItemRuleSet`.
- `MaxRules` (20) and `MaxValueLength` (500) are only in the schema DTO; create does not enforce them. Not added here (behaviour change).
- Stored rows: `DeliveryRuleService.cs:66-71` and the two DTOs (`DeliveryWithLikelihoodDto.cs:115-122`, `ArchivedDeliveryProjection.cs:64-71`) read `RuleDefinitionJson` leniently (null or empty -> empty set). A stored rule-based Delivery with zero conditions, a source-bound row with blank key, or a blank note can exist and must still load.
- Existing pins: `DeliveriesControllerTest.cs:1453` (source message), `DeliveryNotesControllerTest.cs:257, 267` (note message, asserts a `BadRequestObjectResult` returned by the action). No test pins the rules message (grep, tests dir).
- Existing exception filters: `API/Filters/DeliveryArchivedExceptionFilter.cs` (409 ProblemDetails), registered `Program.cs:298-299`. No filter yet maps an invalid-value refusal.
- `DeliveryNote` has public setters (`Models/DeliveryNote.cs:7-27`), EF maps it by convention (`Data/LighthouseAppContext.cs:656-672`); only creator is the controller (`:68`); tests: `API/DeliveryNoteAuthorshipTest.cs` builds it with `new DeliveryNote { ... }`.

**Touched by Story 6384 too**
- `DeliveryNotesController` writes through `DbContext` (`:77, :143`) and sits in `WritesIntoAnotherContextsTable.cs:45`, `RepositoryLeakRatchetArchUnitTest.cs:34`; `DeliveriesController` in `:33`, `WritesIntoAnotherContextsTable.cs:43-44`, `OtherModulesReadUnitsThroughThePortsArchUnitTest.cs:36`. S10 B/C moves the write path and `Delivery.Portfolio` (a navigation to Portfolio, ADR-291 round 8 item 1). This story keeps every one of those lines unchanged. Conflict risk is the controller files and `Delivery.cs` themselves: run after S10 B3/B4 are merged, or rebase; edits are in different methods.

## 3. Design

**Types** (all `Lighthouse.Backend.Models`, next to `Delivery`, as `DeliveryArchivedException` is; Promises context; new)
- `DeliverySource` (value, record): `Named(key, reference)` refuses `IsNullOrEmpty` on either, same test as today. Held transiently; `Delivery.BindToSource(DeliverySource)`. The columns `SourceKey`/`SourceReference` stay strings.
- `DeliveryRuleSet` (value): `Of(mode, conditions)`; normalises mode (and/or, case-insensitive, default and) and refuses zero conditions. `ToDefinitionJson()` serialises through `WorkItemRuleSetJson`; `ToWorkItemRuleSet()` hands `IDeliveryRuleService` the type it takes (`DeliveryRuleServiceApiPreservationTest` pins that signature). `Delivery.SelectFeaturesByRule(DeliveryRuleSet)` replaces the (json, version) pair; version is the constant `WorkItemRuleSet.SchemaVersion`. It owns the mode normaliser; `DeliveryRulesController.NormaliseMode` calls it (one owner for the fact). Level-neutral: keyed by nothing, a later "item on a level" holds it unchanged.
- `DeliveryNoteText` (value): `Of(raw)` trims, refuses blank. `DeliveryNote.Write(deliveryId, text, createdAt, author)` and `Edit(text, at)`; setters become private (EF still fills them).
- `InvalidValueException` (changed/new, shared): a base for "a value refused when built", message is the HTTP text. `InvalidValueExceptionFilter` in `API/Filters` returns `BadRequestObjectResult(message)` (plain string, as today, not ProblemDetails). Reusable by F1/F2 value objects (Q2 says they refuse when built).

**How a refusal reaches the caller**: the controller builds the value at the step where the check stood (so the order in section 2 is unchanged), the constructor throws, the filter answers 400 with the same string. The rule-set value is built right after the license check, the source value first, the note text before the author lookup (add) and after `MayModify` (update). Nothing is saved on a refusal: the request ends before `Save`.

**Stored rows**: nothing is validated on load. EF keeps mapping `RuleDefinitionJson` (string), `SourceKey`/`SourceReference` (string), `Text` (string); the values are not mapped, so no column, converter or migration. Reads keep the lenient `WorkItemRuleSetJson.Deserialize`. Oracle pins this.

**Chosen**: smart-constructor value objects (ADR-291 Q2 pattern, "parse, don't validate"); one shared exception plus filter, matching the existing `DeliveryArchivedExceptionFilter` precedent. **Rejected**: (1) refusing inside `WorkItemRuleSet` (shared with teams, whose empty sets are legal); (2) a result type returned to the controller (leaves an `if` in the controller); (3) a ProblemDetails body (changes the response shape); (4) validating on load (breaks stored rows); (5) one generic "RuleSet" type for Delivery and refinement (row 10 is #6782's and differs).
Paradigm: object-oriented, as the repo. Formal checking: N/A, because these are three stateless total refusals on a string/list, no state machine, concurrency or temporal law; a property test over generated blank strings and condition lists covers them (below).

## 4. Slices (each releasable alone)

| # | Slice | Files (rough) | Rigor | Public oracle (fast lane) |
|---|---|---|---|---|
| 1 | Note: `DeliveryNoteText`, `DeliveryNote.Write/Edit`, `InvalidValueException` + filter + registration | ~8 (4 prod, `Program.cs`, 3 tests incl. updating `DeliveryNoteAuthorshipTest`) | standard | Drive `DeliveryNotesController.AddNote`/`UpdateNote` with blank text (null, "", "  ", "\t") through the filter: 400 and `A note needs some text.`; a refused add creates no profile (today it does not). Property: any whitespace-only string refuses, any other text is stored trimmed. RED today: no refusal exists below the controller (new values and `Write` absent; the behavioural part is "blank refused when the note is built"). Falsifier: a mutant that skips the trim or moves the profile lookup first. Stored blank note still loads and lists. |
| 2 | Rule set: `DeliveryRuleSet`, `SelectFeaturesByRule(DeliveryRuleSet)`, demo data, `NormaliseMode` | ~7 | standard | `CreateDelivery` and `UpdateDelivery` with RuleBased and no rules, premium: 400 and the message; free license with no rules: 403 (order); empty rules with unknown portfolio: 400 (order); mode `OR`/`or`/unknown normalised as before; a stored rule-based Delivery with zero conditions still loads and its DTO reads. RED today: no aggregate-level refusal. |
| 3 | Source: `DeliverySource`, `BindToSource(DeliverySource)`; controller check gone | ~6 | thorough (update path mutates before save, order of 400/403/404/503) | Create and update with SourceBound and blank key or reference: 400 and message, before the license 403 and before any source lookup (resolver mock never called); a bound Delivery updated with a blank source is unchanged and its version token unmoved; releasing from a source with blank source fields still works. Name check still `Name is required`. Stored row with blank key still loads. |

No slice 4 or 5: ADR-291 rows 3, 5, 7 and ARCHITECTURE.md §4 are updated at finalize (the "Moved by" cells go to done; the ADR's line numbers for these rows are stale, current ones are in section 2).

## 5. Shared files

- `Program.cs:298-299` (filter registration), only slice 1.
- New `Models/InvalidValueException.cs` and `API/Filters/InvalidValueExceptionFilter.cs`: F1 #6782 and F2 #6783 need the same pair. **Do not run F1/F2 beside slice 1**; whichever lands first owns them, the other reuses.
- `Lighthouse.Backend.Tests/Architecture/PromisesMembershipArchUnitTest.cs` (TestCase rows around `:92-110`: new `Delivery*` types in Models, `ReachedByTheKernel`) and `KernelCatalogue.cs` (near `:150`): add a row per new type if the test names it at build (not run here; verify with `dotnet build` + the two tests).
- Not edited: `RepositoryLeakRatchetArchUnitTest.cs`, `WritesIntoAnotherContextsTable.cs`, `TestHostUseGuardTest.HostUsersStillToMove.cs` (S10 owns them). If a touched host test moves down, its entry comes off the host-users list: that is S10-shared, so only that one line.
- Production files: `DeliveriesController.cs`, `DeliveryNotesController.cs`, `DeliveryRulesController.cs`, `Models/Delivery.cs`, `Models/DeliveryNote.cs`, `Platform/DemoData/DemoDataService.cs`. Tests: `DeliveriesControllerTest.cs`, `DeliveryNotesControllerTest.cs`, `DeliveryNoteAuthorshipTest.cs`, `Delivery` model tests (the other agent is editing test files now: rebase).

## 6. UI

None. Same status codes and message strings; no route, DTO or schema change; web UI, API, CLI and MCP see identical responses (the frontend only displays the 400 text). One real change is invisible: nothing new is stored, and a refusal still saves nothing.

## 7. Questions for the maintainer

None. Engineering choices decided: values in `Models` next to `Delivery`; one shared invalid-value exception and filter; plain-string 400 body kept; name-required duplicate left alone; `MaxRules` not enforced.

## 8. Checklist lines

- RBAC: N/A, because no permission or scope changes; the scope check stays first.
- Lighthouse-Clients (CLI/MCP): N/A, because the API shape and messages are unchanged.
- Website: N/A, because nothing user-facing changes.
- Docs: ADR-291 rows 3, 5, 7 and ARCHITECTURE.md §4 at finalize; no user docs.
- Demo data: code change only (`DemoDataService.cs:188, 207` use the new call); data identical.
- Usage-data event: N/A, because no feature a user can start is added.
- Context map (ADR-270): Promises only; no new term, edge or event.
