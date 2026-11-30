# Mutation testing — Epic 6474 feature B, slice S2 (one refresh per unit)

Run 2026-11-30 against branch `wip/epic-6474-feature-b-s1`: run A on `75b390b7e` (S2 as reviewed), the kill round on `cee0ab47c` (S2 plus
the tests below). S2's changes are `eaa84b994..HEAD`. Gate is 80 % kill rate on each stack touched.

**S2 meets the gate: 98.51 % (66 of 67) on the lines S2 changed, across all 8 production files it changed with logic**, after one kill round.
The one survivor left is the start delay of the schedule, which no test can observe without a real wait (see below).

| stack | run | score | tested | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | run A, 8 files (`stryker.6474b.S2.backend.json`), all lines | 57.99 % | 219 | 127 | 30 | 0 | 62 | 5 m 59 s |
| Backend | run A, changed lines only | 32.84 % | 67 | 22 | 5 | 0 | 40 | — |
| Backend | kill round, 7 files (`stryker.6474b.S2.backend.kill.json`), all lines | 78.08 % | 219 | 170 | 38 | 1 | 10 | 6 m 50 s |
| Backend | **kill round, changed lines only** | **98.51 %** | 67 | 66 | 1 | 0 | 0 | — |
| Frontend | N/A: S2 changed no frontend file | — | — | — | — | — | — | — |

"Changed lines" counts mutants on lines `git diff -U0 eaa84b994 HEAD` marks as added or changed (counter:
`scratchpad/b-s2/mut-count.py`, the S1 counter with base `eaa84b994`). Stryker.NET mutates whole files, so the "all lines" rows include
untouched code of `UpdateServiceBase.cs`, `PortfolioUpdater.cs`, `TeamUpdater.cs` and `WorkItemsModule.cs`. The kill round drops
`RefreshEligibility.cs`, which carries no mutant (two records and an enum).

Configs, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file ../../docs/feature/epic-6474-b-one-refresh/mutation/<config> --output <folder>`:
`stryker.6474b.S2.backend.json` (run A), `stryker.6474b.S2.backend.kill.json` (kill round).

## Backend

### How the runs were scoped, and why

- **Scope**: `UnitId.cs`, `UnitUpdater.cs`, `RefreshEligibility.cs`, `UnitRefreshEligibility.cs`, `WorkItemsModule.cs`, `TeamUpdater.cs`,
  `PortfolioUpdater.cs`, `UpdateServiceBase.cs`. Left out: `Program.cs` (two registration lines removed, no new logic) and the pure
  declarations `LevelRole.cs`, `IUnitRefreshSteps.cs`, `IUnitRefresh.cs`.
- **One run** of 8 files: the filter's plain `dotnet test --no-build` took 3 s (98 tests), so no split was needed.
- **No acceptance suite**, as in S1 and feature A: the S2 oracle (`Tests.Acceptance.OneStructure.OneRefreshPerUnitTest`) runs for no
  mutant. That is what left `UnitUpdater`, `UnitId.Role` and the module's registration without coverage in run A.
- **Filter**: the unit-test classes that name a mutated type: `TeamUpdaterTest`, `PortfolioUpdaterTest`, `UpdateServiceBaseTest`,
  `RefreshLogKeepsTheSyncModeTest`, `Slice01SkippedEntityLogTest`; the kill round adds the four new classes. `LogsControllerTest` names
  `PortfolioUpdater` only as a string and is left out.
- **`coverage-analysis: perTest`**, as in S1.

### Per file, changed lines (score / tested / killed / survived / timeout / no coverage)

| file | run A | kill round |
| --- | --- | --- |
| `Modules/OrganisationSetup/Contracts/UnitId.cs` | 0.00 % / 1 / 0 / 0 / 0 / 1 | 100.00 % / 1 / 1 / 0 / 0 / 0 |
| `Modules/WorkItems/Adapters/Background/UnitUpdater.cs` | 0.00 % / 33 / 0 / 0 / 0 / 33 | 96.97 % / 33 / 32 / 1 / 0 / 0 |
| `Modules/WorkItems/Application/Refresh/RefreshEligibility.cs` | — / 0 | not in the round |
| `Modules/WorkItems/Application/Refresh/UnitRefreshEligibility.cs` | 80.00 % / 10 / 8 / 1 / 0 / 1 | 100.00 % / 10 / 10 / 0 / 0 / 0 |
| `Modules/WorkItems/WorkItemsModule.cs` | 0.00 % / 5 / 0 / 0 / 0 / 5 | 100.00 % / 5 / 5 / 0 / 0 / 0 |
| `Services/.../Update/PortfolioUpdater.cs` | 85.71 % / 7 / 6 / 1 / 0 / 0 | 100.00 % / 7 / 7 / 0 / 0 / 0 |
| `Services/.../Update/TeamUpdater.cs` | 85.71 % / 7 / 6 / 1 / 0 / 0 | 100.00 % / 7 / 7 / 0 / 0 / 0 |
| `Services/.../Update/UpdateServiceBase.cs` | 50.00 % / 4 / 2 / 2 / 0 / 0 | 100.00 % / 4 / 4 / 0 / 0 / 0 |
| **total** | **32.84 % / 67 / 22 / 5 / 0 / 40** | **98.51 % / 67 / 66 / 1 / 0 / 0** |

### Kill round

Commit `cee0ab47c`, tests only, no production edit. Four new classes and two touched ones:

- `UnitRefreshEligibilityTest`: each level at and one over its free-tier limit, Premium, a unit that needs item types (with and without
  Premium, over the limit), a missing unit and an unknown level refused.
- `UnitIdTest`: the role of a team, a portfolio, and the refusal of an unknown level with its full message.
- `UnitUpdaterTest`: a team's and a portfolio's refresh reach only their level's steps; a level without steps is refused; the schedule
  refreshes the units each level's own `RefreshAfter` makes due (at the edge, and not one minute before) and writes its log lines; a failed
  round is logged and the next round still runs.
- `WorkItemsModuleTest`: `AddWorkItems` registers both levels' steps in order and one `UnitUpdater` as `IUnitRefresh` and as hosted service.
- `TeamUpdaterTest`, `PortfolioUpdaterTest`: the free-tier error and the line for a unit kept for its item types are read as text, not
  counted.

Break check: two rounds of compiling breaks in the production lines (free-tier `>` to `>=`, `IsDue` `>=` to `>`, hosted-service line
removed, log and refusal texts changed, `ThrowIfNull` removed, the item-types rule made Premium-dependent, dispatch fixed to the leaf, the
two roles swapped). Every new class went red; the production diff was empty after `git checkout`. Tests not seen red on their own break:
`TriggerUpdate_ATeam_RunsTheLeafStepsForItsNumberOnly`, `For_WithoutPremium_LevelOneUnitOverTheFreeTierLimit_IsSkippedForTheFreeTier`,
`For_WithPremium_LevelOverTheFreeTierLimit_Refreshes`, `For_UnitThatNeedsItemTypes_IsSkippedForItsItemTypesEvenWhenTheLevelIsOverTheFreeTier`
(each is a mirror of a broken neighbour; Stryker killed every mutant on their lines).

### Survivor left on changed lines

| location | mutation | verdict |
| --- | --- | --- |
| `UnitUpdater.cs:36` | `await Task.Delay(StartDelay)` removed | not killable at unit level: `Task.Delay` reads the real clock, not the injected `TimeProvider`, so a test would have to wait out a real start delay; the test uses a start delay of 0, where the mutant is equivalent |

### Finding for the product owner (not fixed: no production edits in this run)

A round of `UnitUpdater` that throws skips its interval `Task.Delay`, so the schedule loops at once with no pause, and because
`ExecuteAsync` starts the two levels' loops with `Select` and the failing loop never yields (no `await` is reached), the other level's
schedule does not start until the host stops. `UpdateServiceBase` already skipped the delay on a failure, but there each level was its own
hosted service. `UnitUpdaterTest.Schedule_ARoundThatFails_IsLoggedAndTheNextRoundStillRuns` pins only what holds today (logged, next round
runs); its first draft, which asserted a clean stop, failed on this.
