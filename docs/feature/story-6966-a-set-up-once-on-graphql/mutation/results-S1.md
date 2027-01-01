# Mutation testing — 6966 part A, slice S1 (words, switches and data freshness over GraphQL)

Run 2027-01-01 against `bb6e96255`, changes since `c9fcfa99c`. Gate is 80 % kill rate on each module, on both stacks.

| module | score, first run | score, after the kill round | tested | killed | survived or uncovered | timeout |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, Organisation set-up (18-file run, 14 files) | 88.71 % | **93.55 %** | 62 | 58 | 4 | 0 |
| Backend, the four controllers in `API/` | 92.50 % | **92.50 %** | 80 | 74 | 6 | 0 |
| Frontend, `src/modules/organisation` | 97.50 % | **100 %** | 40 | 40 | 0 | 0 |
| Frontend, the changed lines of the callers | 69.23 % | **76.92 %** | 13 | 10 | 3 | 0 |
| Frontend, both together | 90.57 % | **94.34 %** | 53 | 50 | 3 | 0 |

The callers serve the Organisation module and are counted with it. On their own they stay under 80 %: the three
survivors are dependency lists no test can tell apart (see below), and every other mutant on those lines is killed.

The slice's own backend lines: 20 of 28 in the first run, 22 of 28 (78.57 %) after it. The six left are the
`UnreachableException` messages of closed outcome types; without them it is 22 of 22. Organisation set-up alone:
21 of 25 (84 %). Controllers alone: 1 of 3, the two others being such messages.

Wall clock: backend 3 m 27 s, kill round 3 m 01 s; frontend 8 m 26 s, kill round 4 m 06 s (incremental, 50 of 53 reused).

Configs: `stryker.6966-A-S1.backend.json`, `stryker.6966-A-S1.frontend.json`, `vitest.stryker.6966-A-S1.mutation.ts`.

## Backend

`WordsSwitchesAndFreshnessOverGraphQlTest` sits under `Tests/Acceptance/` and is in the filter: it runs the schema in
process and starts no host, and it is what proves the new GraphQL fields. `check-stryker-config.py` accepts it, as it
looks at the class names in the filter.

### Closed by this pass
- `DataFreshnessFields`, order by level turned around: `DataFreshnessFieldsTest` (the levels are listed from the lowest up).
- `SetOptionalFeatureField`, empty sentence for an unknown switch:
  `OptionalFeatureSwitchingTest.A_switch_nobody_knows_is_refused_naming_it_and_where_the_keys_are_listed`.

The kill round ran only the files concerned (the four classes that reach them), so the "after" figures add its new
kills to the first full run.

### Killed only from outside the run's filter
- `LevelFreshnessService` line 36, the "freshness changed" event not published (older line): fails
  `OneFreshnessValueTest.A_Team_is_requested_at_the_check_that_saving_a_lower_value_wakes_without_waiting_for_the_next_check`.
  Shown by removing the publish by hand (1 of 14 failed), then restored. The module has no test of its own for it.

### Accepted survivors
- The `_ => throw new UnreachableException(...)` message in `AppSettingsController`, `OptionalFeaturesController`,
  `RefreshEveryUnitField`, `SaveTerminologyField`, `SetDataFreshnessField`, `SetOptionalFeatureField`: the outcome types
  have private constructors, so no value reaches the arm.
- `TerminologyController`, message of the same kind on its `InvalidOperationException` (older line).
- `AppSettingsController.GetFeatureOrdering`, empty answer object (older line, not changed by this slice).
- `LevelsController`, `Single` to `SingleOrDefault` twice (older lines): an organisation always has exactly one leaf level.

### Not mutated
- `OptionalFeatureAnswer`, `Term`, `TermInput`, `LevelFreshness`, `SetUpPayload`, `SetUpRefusal`, the reason enum and the
  outcome records without logic: plain data.
- `OrganisationSetupModule`: registrations. `ILicenseService`, `LicenseGuardAttribute`, `ILevelFreshnessSettings`: one shared
  constant and a signature.
- Generated files and `openapi/v1.json`.

## Frontend

### Closed by this pass
- `optionalFeatureOperations`, a refused switch change taken as a success: `switches/optionalFeatureOperations.test.ts`.
- `useFeatureOrdering`, any switch read as the ordering one: the existing test "reports the tracker owning the order
  before anybody has chosen" passed on the hook's starting value without waiting for the answer; it now waits for it.

### Accepted survivors
- `TerminologyConfiguration.tsx:54`, `useFeatureOrdering.ts:59`, `useUpdateAll.ts:67`: the dependency list of a
  `useCallback` emptied. The API object comes from the context and stays the same for the life of the component.
