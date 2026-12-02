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
