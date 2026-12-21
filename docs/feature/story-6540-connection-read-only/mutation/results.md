# Mutation testing — 6540 (reading one connection no longer writes)

Run 2026-12-21 against branch `lane/story-6540-connection-read-only` @ `4423e1b6f`. Gate is 80 % kill rate on the changed lines (backend only; no frontend files changed, so the frontend run is N/A).

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, changed lines, first run (Stryker.NET) | **79.31 %** | 29 | 23 | 6 | 0 | 12 m 56 s (whole run) |
| Backend, changed lines, after the kill round | **89.66 %** (100 % without the 3 accepted survivors) | 29 | 26 | 3 | 0 | + 3 m 29 s (round 2) |
| Backend, whole files except the Jira connector, first run | 88.0 % | 299 | 263 | 25 | 0 | same run |
| Backend, whole files incl. the Jira connector, first run | 40.55 % | 1344 | 538 | 273 | 7 | same run |

The whole-file figure with the Jira connector is not the measure: the connector is a 4,000-line file of which the story changed one call, and the unit tests of the filter reach only part of it (515 mutants with no coverage, 248 survivors in older code). The changed lines are scored from `mutation-report.json` against `git diff -U0 f227e224b~1 HEAD`.

Configs: `stryker.6540.backend.json` (first run), `stryker.6540.round2.backend.json` (kill round, model file only). Concurrency 2, `perTest` coverage, filter built from test class names, no host, container, acceptance or live-connector class. The config check printed `OK` for both. "Will be tested" was 818 mutants over 8 mutate globs (PredefinedAdditionalFields.cs produced none).

## Backend

| file | tested (first run, with no-coverage) | killed | survived | no coverage | changed lines |
| --- | --- | --- | --- | --- | --- |
| Models/WorkTrackingSystemConnection.cs | 45 | 39 | 6 | 0 | 15 of 18 killed; 17 of 18 after the round |
| API/DTO/WorkTrackingSystemConnectionDto.cs | 13 | 10 | 3 | 0 | 1 of 1 |
| API/WorkTrackingSystemConnectionController.cs | 95 | 84 | 6 | 5 | no changed mutants |
| API/WorkTrackingSystemConnectionsController.cs | 54 | 43 | 7 | 4 | 1 of 1 |
| Connections/ConnectionSaveService.cs | 85 | 82 | 1 | 2 | 1 of 1 |
| Jira/JiraWorkTrackingConnector.cs | 1045 | 275 (+7 timeouts) | 248 | 515 | 0 of 1; 1 of 1 after the round |
| Startup/PredefinedAdditionalFieldsSeeder.cs | 7 | 5 | 2 | 0 | 5 of 7 |
| Application/PredefinedAdditionalFields.cs | 0 | - | - | - | nothing to mutate |

TrackerIntegrationModule.cs (one DI registration line) and IPredefinedAdditionalFields.cs (an interface) were not mutated: no logic.

### Closed by this pass

- `AdditionalFieldsAsServed_TwoStoredRowsOfAPredefinedName_OnlyTheFirstFollowsTheTracker` pins that only the first stored row of a predefined name takes the tracker's reference and a duplicate keeps its own (killed the "always resolved" conditional).
- `AdditionalFieldsAsServed_PredefinedRowTheTrackerDoesNotResolve_KeepsItsStoredReference` pins the fallback to the stored reference when the tracker resolves no field of that name (killed `FirstOrDefault()` to `First()`).
- `GetWorkItemsForTeam_ReadingTheTeam_RegistersTheFlaggedFieldOnItsConnection` pins that Jira's read of a team registers the Flagged field on the connection (the removed-statement mutant on the Jira connector's registering call). Proved by a deliberate break: with the call deleted the test fails, with it restored it passes. The Jira file was not re-run whole, as its other 1,000 mutants are older code.
- Round 2 on the model file: the changed lines went from 15 of 18 to 17 of 18 killed.

### Accepted survivors

- Model line 174, "conditional true" on `field.IsPredefined ? ResolvedReferenceOf(...) : field.Reference`: equivalent. For a field that is not predefined, `ResolvedReferenceOf` finds no stored predefined row that is the same object, so it returns the stored reference too. No input can tell the two apart.
- Seeder line 41, statement removal and string mutation of the `LogWarning` call: the log text and the log call have no observable effect; the behaviour that matters (a failing save does not stop start-up) is already pinned by the seeder test.
- Survivors in older code of the first four files (outside the changed lines) are not part of this Story's gate and were not triaged.

### Not mutated

TrackerIntegrationModule.cs and IPredefinedAdditionalFields.cs (no logic). Live-connector test classes (`JiraWorkTrackingConnectorTest` and the like) were left out of the filter on purpose; the Jira connector is covered here only through stub-based classes.
