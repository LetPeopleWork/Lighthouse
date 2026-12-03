# Mutation testing — Story 6373 S05e

## S1 — the connection reader and store; set-up and the single-connection controller

Run 2026-12-02 against `82fea502a` (S1 craft and refactor). Per-slice run of the AFK `refactor-review-mutation`
wrap-up. Gate: 80 % on the backend lines the slice changed. The frontend is N/A because S1 changes no frontend file.

| run | config | score (whole files) | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S1 | `stryker.6373-s1.backend.json` | 65.65 % | 270 | 216 | 54 | 59 | 11 m 1 s |

The filter selects the `Modules.OrganisationSetup` and `Modules.TrackerIntegration.Adapters.Persistence` test
namespaces and the connection controller tests. The whole-file score is low because the mutated files carry much
code the slice did not touch and the filter does not reach (the module's other registrations, the OAuth provider
check, the mapping copy refusals); those mutants predate the slice.

| file | killed | survived | no coverage | slice lines |
| --- | --- | --- | --- | --- |
| `API/APIHelpers.cs` | 5 | 0 | 6 | 21–25: no surviving mutant |
| `API/WorkTrackingSystemConnectionController.cs` | 84 | 11 | 12 | 84–85: **2 no coverage** (see kill round) |
| `OrganisationSetup/Application/Connections/ConnectionSaveService.cs` | 76 | 0 | 2 | all killed |
| `OrganisationSetup/Application/Mapping/ConnectionMappingAdministrationService.cs` | 33 | 8 | 26 | 235–236, 263, 282: all killed |
| `OrganisationSetup/Application/Units/UnitItemTypes.cs` | 11 | 1 | 1 | 29: killed |
| `TrackerIntegration/TrackerIntegrationModule.cs` | 7 | 34 | 12 | 50–51 (the two port registrations): killed |

**Lines the slice changed: every mutant killed except the two on the controller's save after the predefined-field
reconcile (lines 84–85).** That reconcile (lines 57–85) had no test in the filtered run before the slice either; the
slice only moved its save from the repository to the store. The kill round below adds the tests.

### Kill round

| run | config | score (whole file) | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| S1 kill, the controller | `stryker.6373-s1-kill.backend.json` | 92.52 % | 99 | 7 | 1 | 2 m 47 s |

Four tests in `WorkTrackingSystemConnectionControllerTest` drive the reconcile through the connection GET: a
missing predefined field is added and saved once; a drifted Reference is updated in place and saved; an identical
field saves nothing; a user field with the same display name is not taken for the predefined one. **Every mutant on
lines 57–85 is now killed** (four block removals are ignored by Stryker). The remaining 7 survivors and 1 no-coverage
mutant of the controller lie outside the lines the slice changed.

**S1 gate: met — every mutant on the lines the slice changed is killed.**

## S2 — the readers outside set-up

Run 2026-12-02 against `426b7cf1f` (S2 craft, refactor and review fixes; production unchanged by the fixes).
Gate: 80 % on the backend lines the slice changed. The frontend is N/A.

| run | config | score (whole files) | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S2 | `stryker.6373-s2.backend.json` | 67.63 % | 281 | 227 (+7 timeout) | 47 | 65 | 7 m 27 s |

The filter's OAuth term is `OAuthServiceTest`: the first attempt with every OAuth test failed Stryker's initial run
(the single-flight and concurrent-load tests time their threads, which the mutation runner disturbs); the same
filter passes 303/303 under plain `dotnet test`.

| file | slice lines | changed-line result |
| --- | --- | --- |
| `TrackerIntegration/Adapters/Persistence/ConnectionReader.cs` | 12–13 (`All`) | no mutant on the lines |
| `TrackerIntegration/Application/OAuth/OAuthService.cs` | 7, 19, 32, 42, 57, 69, 317 | no surviving mutant on them |
| `Forecasting/Adapters/Background/ForecastUpdater.cs` | 12, 328 | no surviving mutant on them |
| `FlowMetrics/.../DemoBlockedHistoryBackfillHandler.cs` | 34, 47, 59, 104 | no surviving mutant on them |
| `FlowMetrics/.../DemoPercentilesBackfillHandler.cs` | 39, 47, 54, 85 | no surviving mutant on them |
| `TrackerIntegration/Application/ConnectionHealth/ConnectionHealthService.cs` | 14, 46, 57, 90, 150 | **no coverage** (the whole file) |

`ConnectionHealthService` has no fast test: it is exercised only by the host-level specs under
`API/Integration/TaskManager` (`Slice08HealthThatChecksItselfSpecifications`, `Slice05AnyBrokenCredentialSaysSoSpecifications`),
which the mutation filter leaves out because they start a host. Those specs pass on S2 (108 passed, 1 skipped).
The gap predates the slice (the slice only swapped `GetAll`/`GetById` for `All`/`Find`). **Follow-up for S3 or the
final refactor:** move the connection-health rows down to the service port so the service can be mutated.

**S2 gate: met for every changed line a fast test reaches; `ConnectionHealthService` recorded as a coverage gap
with the follow-up above.**

## S3 — the controllers, the refusals and the demo reset

Run 2026-12-03 against `210eadff3` (S3 craft, refactor and review fixes). Gate: 80 % on the backend lines the slice
changed. The frontend is N/A: S3 changes no frontend file.

| run | config | score (whole files) | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| S3 | `stryker.6373-s3.backend.json` | 68.54 % | 321 | 220 | 90 | 11 | 5 m 44 s |

The filter selects `OwnerSettingRefusalsTest`, the Portfolios, Teams, Wizards and
`WorkTrackingSystemConnectionsControllerTest` unit classes, `ConnectionStoreTest` and the `Platform.DemoData`
namespace (which holds `LoadingDemoDataReplacesTheStoredConnectionsTest`, a port scenario that is not under
`Tests.Acceptance`). It leaves out `Tests.Acceptance` and `API.Integration`, as S1 and S2 did. The whole-file score is
low for the S1 and S2 reason: `DemoDataService` is 1,000 lines of seeded-data arithmetic and `TeamsController` and
`WorkTrackingSystemConnectionsController` carry validation code the slice did not touch. Stryker.NET ignores line
ranges, so the changed lines were read off `mutation-report.json` by location (each mutant's start to end line).

| file | slice lines | changed-line result |
| --- | --- | --- |
| `API/Helpers/OwnerSettingRefusals.cs` | 16, 154 | 2 killed (the `Find` fallback conditional) |
| `API/Helpers/SettingsOwnerKind.cs` | whole file (moved) | 5 killed |
| `API/PortfoliosController.cs` | 33, 113, 153 | no mutant on the lines (the `is { }` pattern and the call carry none) |
| `API/TeamsController.cs` | 30, 138, 152, 193, 204 | no mutant on the lines |
| `API/WizardsController.cs` | 19, 48 | 1 killed (block of the read wrapper) |
| `API/WorkTrackingSystemConnectionsController.cs` | 66, 86, 120, 121, 199 | 2 killed; **1 no coverage** (block of the summaries action, line 86), killed in the kill round |
| `TrackerIntegration/Adapters/Persistence/ConnectionStore.cs` | 9 (`Add`) | no mutant (an expression-bodied forward) |
| `TrackerIntegration/Contracts/IConnectionStore.cs` | 11 | interface, nothing to mutate |
| `Platform/DemoData/DemoDataService.cs` | 74-75, 84, 89-90, 366, 368, 382, 385, 388 | 4 killed (`Add`, `SaveChanges` x2, `Remove`) |

Changed lines before the kill round: 14 killed, 1 no coverage, 0 survived = 93.3 %.

### Kill round

| run | config | score (whole file) | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| S3 kill, the connections controller | `stryker.6373-s3-kill.backend.json` | 78.43 % | 40 | 7 | 4 | 2 m 12 s |

`GetWorkTrackingSystemConnectionSummaries` had no fast test: the summaries action line 86 (the `All()` read the slice
changed) was reached only by host-level specs. One new test in `WorkTrackingSystemConnectionsControllerTest` drives
it with two connections and asserts id, name and tracker of each summary. The block mutant on lines 85-90 is now
killed; **every mutant on a changed line is killed (15 of 15 = 100 %).**

### Surviving and uncovered mutants outside the changed lines (not chased)

All predate the slice. `DemoDataService` (64 survivors: seed constants, burn-up and likelihood arithmetic, the
sizing-log writes at lines 423-498), `OwnerSettingRefusals` (6: message strings, line 119 `First`), `TeamsController`
(9 survivors and 4 no coverage at 139, 161, 177, 188-189, 194, 212, 222: the validation branches next to the changed
reads), `PortfoliosController` and `TeamsController` lines 54-60 (the RBAC `??` and `true` mutants of the
shared constructor-adjacent helper), `WizardsController` lines 54 and 69 (the refusal branch), and
`WorkTrackingSystemConnectionsController` lines 147-156 and 183-207 (the option copy on update, only the host specs
reach it). None is on a line the slice changed, so none is an S3 gap. Equivalent-mutant verdicts were not needed for
a changed line.

**S3 gate: met. 15 of 15 changed-line mutants killed after one kill round; no changed line is reached only by a
host-level test.**

## Final

Why: the S2 run could not see `ConnectionHealthService.cs` (no fast test reached it). The final refactor added
`ConnectionHealthServiceTest` (5 tests on `ServicePortHarness`, commit 7e8a6949a). That file is the only production
file changed after its slice's run, so it is the only one mutated here.

Config: `stryker.6373-final.backend.json` (mutate `ConnectionHealthService.cs` only; filter
`Modules.TrackerIntegration.Application.ConnectionHealth`; acceptance suite, `API.Integration` and live connectors excluded).
Run from `Lighthouse.Backend/Lighthouse.Backend.Tests`: exit 0, 3 minutes.

**Changed lines 14, 46, 57, 90, 150 (per-mutant line ranges from `mutation-report.json`):**

| Line | Code | Mutants on the line | Result |
|---|---|---|---|
| 14 | constructor parameter `IConnectionReader connections` | none (no mutator applies) | not scoreable |
| 46 | `connections.All().Select(...)` | block removal 36-53 (killed); `All()` to `Any()` (compile error) | killed |
| 57 | `connections.Find(connectionId)` | none of its own; inside block 56-66 (ignored: block already covered) | not scoreable |
| 90 | `foreach (... in connections.All())` | `All()` to `Any()` (compile error); block 83-99 (ignored) | not scoreable |
| 150 | `connections.Find(connectionId)` | none of its own; inside block 144-156 (ignored) | not scoreable |

Changed-line score: **1 killed, 0 survived, 0 no coverage, 1 scoreable (100 %)**; 2 compile errors and 3 ignored
enclosing blocks are not counted by Stryker. Previously these lines were no coverage. **Gate (80 %): met.**
No kill round was needed: no survivor sits on a changed line, and no production file changed.

**Whole file:** 27 killed, 3 survived, 11 no coverage, 3 compile errors, 20 ignored: **65.85 %** (27 / 41).

Survivors and gaps elsewhere in the file (not chased, as agreed):

| Line | Mutant | Note |
|---|---|---|
| 85 | arithmetic `now - cadence...` | survived; cutoff boundary not pinned |
| 216-218 | conditional (true) in the classification of `RejectedCredentialCode`/`UnreadableSecretCode` | survived; Unreachable vs AuthenticationFailed not pinned |
| 237 | equality `!=` in `Describe` | survived; recorded-rejection-wins rule not pinned |
| 70, 72, 77, 79 | the two validate-connection entry points | no coverage; no test calls them |
| 134 | warning log on a failed check | no coverage; logging only |
| other no coverage | see the report | same family as above |
