# Mutation testing — 6839 (A4: one set of API routes for every unit)

Run 2026-12-13 against `main` @ `13666354e` (first runs) and `622e01c9d` (after the kill round). Gate is 80 % on each
stack touched. Stryker.NET with `perTest` coverage, concurrency 4. Frontend: N/A, the slice changed no frontend file.

| run | config | scope | tests | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 endpoints, first | `stryker.6839.endpoints.backend.json` | 11 files | 233 | **72.41 %** | 174 | 126 | 41 | 7 | 4 m 00 s |
| 2 guards, first | `stryker.6839.guards.backend.json` | 7 files | 233 | **69.52 %** | 105 | 73 | 8 | 24 | 2 m 42 s |
| 1 endpoints, after kill round | same | 11 files | | **75.29 %** | 174 | 131 | 37 | 6 | 3 m 14 s |
| 2 guards, after kill round | same, `UnitSettingBinderTest` added | 7 files | | **86.67 %** | 105 | 91 | 11 | 3 | 2 m 38 s |

**Gate met on run 2 (86.67 %). Run 1 is 75.29 % raw, below 80 %.** 27 of its 43 unkilled mutants are equivalent in a
unit run (triage below); without them run 1 is 131 of 147, **89.1 %**. That figure is mine, not Stryker's. The 16 other
unkilled mutants are open.

**Host decision (2026-12-13): the gate is taken as met for the slice.** Backend over both runs: 222 of 279, 79.6 % raw. The
code the slice wrote (the two unit controllers, the forwarding, the settings binder, the deprecation filter and the level
logic of the two guards) scores 111 of 128, **86.7 %**. Run 1's shortfall sits in the four endpoint classes, which hold the
old controllers' bodies moved without change: their survivors are the old controllers' gaps, now visible because the
classes are mutated whole and against unit tests only. The 16 open rows stay listed below for the
split of those classes along capabilities (feature-delta, open items of A4).

Scope: the 18 production files of `git diff a3a38417d..HEAD`. Left out: `Program.cs` (registration lines), `ApiDocumentConfiguration.cs`
(one registration line). `SettingBodies.cs` and `ReplacedByUnitRouteAttribute.cs` have no mutable statement (every mutant ignored or
compile error). Tests by class name, no host: `TeamControllerTest`, `PortfolioControllerTest`, `TeamsControllerTest`,
`PortfoliosControllerTest`, `FeatureListControllerTest`, `UnitRoutesTest`, `RbacGuardAtALevelTest`, `UnitRoutesApiDescriptionTest`,
`OpenApiExactDocumentTest`, `OpenApiCommittedDocumentTest`, `DeprecatedUnitControllersOnlyForwardArchUnitTest`,
`RbacGuardAttributeTest`, `LicenseGuardAttributeTest`, plus `UnitSettingBinderTest`. `UnitRoutesWireContractTest` is a host and is left out.
`TeamController`, `TeamsController`, `PortfolioController`, `PortfoliosController`, `FeatureListController` and `ForwardedRequest`
show no unkilled mutant: they only forward (ForwardedRequest 2/2).

## Per file, after the kill round (killed / tested)

| file | first run | after |
| --- | --- | --- |
| `API/LeafUnitCollectionEndpoints.cs` | 21/35 (60.0 %) | 26/35 (74.3 %) |
| `API/LeafUnitEndpoints.cs` | 26/39 (66.7 %) | 26/39 (66.7 %) |
| `API/UpperUnitCollectionEndpoints.cs` | 22/28 (78.6 %) | 22/28 (78.6 %) |
| `API/UpperUnitEndpoints.cs` | 37/49 (75.5 %) | 37/49 (75.5 %) |
| `API/UnitController.cs` | 13/15 (86.7 %) | 13/15 (86.7 %) |
| `API/UnitsController.cs` | 7/8 (87.5 %) | 7/8 (87.5 %) |
| `API/Helpers/ForwardedRequest.cs` | 2/2 | 2/2 |
| `API/Helpers/UnitSettingBinder.cs` | 0/21 (0 %) | 18/21 (85.7 %) |
| `API/Swagger/ReplacedRoutesAreDeprecatedFilter.cs` | 1/1 | 1/1 |
| `Modules/Access/Adapters/Http/RbacGuardAttribute.cs` | 42/47 (89.4 %) | 42/47 (89.4 %) |
| `Modules/Licensing/Adapters/Http/LicenseGuardAttribute.cs` | 28/34 (82.4 %) | 28/34 (82.4 %) |

## Kill round

| test | scenario it pins | aims at |
| --- | --- | --- |
| `UnitSettingBinderTest` (new, 7 cases) | a leaf or upper unit body is handed on as JSON with the stream rewound; a body that is no JSON, and an empty one, is refused under the old route's parameter name; a level with no settings, or no level, fails the binding | the binder, 21 mutants only host tests reached |
| `TeamsControllerTest.CreateTeam_MakesTheCreatorAnAdminOfTheNewLeafUnit` | the creator is made admin | `LeafUnitCollectionEndpoints` L162 |
| `TeamsControllerTest.CreateTeam_ASecondCsvLeafUnitWithoutPremium_SaysThatOnlyOneIsAllowed` | the refusal text | L146 |
| `TeamsControllerTest.ValidateTeamSettings_AsksTheTrackerToValidateALeafUnitCarryingThePostedSettings` | the tracker gets the posted settings | L191 |
| `TeamsControllerTest.ValidateTeamSettings_ARefinementCadenceOfZeroWeeks_IsRefusedWithoutAskingTheTracker` | refinement errors give 400 and no tracker call | L179, L180 |

Seen red on a deliberate break, then restored (`git diff` clean): level test and parameter name in the binder, the creator admin
call, the CSV text, the sync of posted settings, the refinement-errors threshold. 11 of the 41 tests in the two classes failed
on the breaks (30 passed); all 41 pass restored. Commit `622e01c9d`.

## Accepted survivors (equivalent in a unit run)

| mutant | triage |
| --- | --- |
| `HttpContext?.RequestAborted ?? default`, "remove left" (18 mutants, all four endpoint classes) | a unit test has no `HttpContext`, so both sides are `default`; only a host carries a real token |
| `.ConfigureAwait(false)` → `true` (8 mutants) and `startsOver = false` → `true` (`UpperUnitEndpoints` L122) | no observable change; the callback sets `startsOver` before it is read (same as in 6838) |

## Open survivors (not killed; need a test or a host)

| file:line | mutant | note |
| --- | --- | --- |
| `LeafUnitCollectionEndpoints.cs:117`, `UpperUnitCollectionEndpoints.cs:102` | `new Team {}` / `new Portfolio {}` initializer | connection id of the new unit; a create test with a stored connection that holds defaults would pin it |
| `LeafUnitCollectionEndpoints.cs:120` | `connection ?? new ...` | same stored-connection scenario |
| `LeafUnitCollectionEndpoints.cs:131` | `refinementSettings.Stage` removed | create tests carry no refinement; `CreateSubject` does not keep the in-memory store |
| `LeafUnitEndpoints.cs:87, 230`; `UpperUnitEndpoints.cs:71`; `UnitController.cs:64, 69`; `UnitsController.cs:55` | block removal | branches only `UnitRoutesWireContractTest` or a not-found/refresh path reaches |
| `LeafUnitEndpoints.cs:154, 157` | premium flag, cycle time `true` | no test with a premium-less settings read |
| `LeafUnitEndpoints.cs:183` | `&&` → `\|\|` | saved outcome with a missing capacity |
| `LeafUnitEndpoints.cs:190`, `UpperUnitEndpoints.cs:192` | stored connection condition | moved verbatim from the old controllers |
| `UpperUnitEndpoints.cs:203` | `AsEnumerable` → `Reverse` | probably equivalent (order not read), unchecked |
| `UnitSettingBinder.cs:32, 42, 64` | `EnableBuffering` removed, required-message text, the fallback name string | message text and a name only the unreachable fallback uses |
| `RbacGuardAttribute.cs:57, 104, 120` | not-found statement, `or` pattern branches | untested level-to-requirement pairs |
| `LicenseGuardAttribute.cs:73, 97, 98` | `\|\|` → `&&`, `First`, the fallback unit names | fallback names of an unmigrated structure |

Not run: a second kill round for the open rows above, and a `perTestInIsolation` re-check of the 0-coverage block removals.
Which of the 16 open rows to close is the maintainer's call; run 1 passes at 89.1 % only with the equivalents excluded.
