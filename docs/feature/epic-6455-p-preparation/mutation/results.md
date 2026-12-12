# Mutation testing, feature P (Epic 6455)

Gate: 80 % kill rate on each stack a slice touches. One run per slice, on its frozen code.

## S1, level numbers (#6846)

Run 2026-12-11 on `52ef155c3`.

| Stack | Score | Config |
|---|---|---|
| Backend (Stryker.NET) | **90.38 %** | `stryker.6846.backend.json` |
| Frontend (StrykerJS) | **98.72 %** (93.59 % before the two tests below) | `stryker.6846.frontend.json` |

The backend filter takes in five wire contract tests: the level addresses and answers are proven only there.

**Closed by this pass**

- The word of the level above while the levels load: `ConnectionMappingTab.states.test.tsx`.
- A Portfolio's settings read the types of level 2: `WorkItemTypesComponent.mapping.test.tsx`, now for a Team and a Portfolio.

**Accepted survivors**

- Seven message texts in the two controllers: no test pins the wording.
- `LevelsController.TheAddedLevel`, `FirstOrDefault` to `First`: both throw when no level was added.
- `LevelId.Of`, always Team: not changed by this slice, and covered by tests outside the filter.
- `UpgradeNotesBox`, the React key of a line.


## S2, throughput (#6847)

First run 2026-12-11 on `424226678`: **77.22 %** (`stryker.6847.backend.json`, 148 mutants), under the 80 % gate.
Kill round: `stryker.6847.kill.backend.json`, only the nine files that still had survivors and only the tests that cover them. **85.40 %** on that narrowed set.

| File | First run | Kill round |
|---|---|---|
| `Throughput.cs` | 64.3 % | 57.1 % (see the note below the table) |
| `ProcessBehaviorSnapshotWriter.cs` | 88.5 % | 96.2 % |
| `LeafCapacityStore.cs` | 84.6 % | 92.3 % |
| `ForecastFilterRuleService.cs` | 74.5 % | 84.3 % |
| `ForecastRunPlan.cs` | 84.2 % | 89.5 % |
| `ForecastingAnswersToFlowMetrics.cs` | 0 % | 100 % |
| `RunChartWorkItemDto.cs` | 0 % | 100 % |
| `PortfolioRunChartWorkItemDto.cs` | 33.3 % | 100 % |
| `RunChartDataDto.cs` | 40.0 % | 80.0 % |

The narrowed filter leaves out the tests that kill the `Throughput` mutants on `Total`, `DaysWithThroughput` and `WithoutDays` (lines 21, 23, 41): they show as not covered in the kill round and were killed in the first run, so that figure is lower only because of the filter. Five tests were added after the kill-round run (the `Throughput` two-day row, the plan's missing Feature WIP, `RunChartDataDto.Total`, recording on a day that has a row); they passed in Test-Fast but no mutation run measured them.

**Closed by this pass**

- `Throughput` equality and hash: `ThroughputTest` (day order does not matter, a longer window is another throughput, one day alike is not enough, the count and the ids each reach the hash).
- `ProcessBehaviorSnapshotWriter`: a band flat on only one of average and upper limit still gets a row; the rolling window reads `days - 1`, fixed dates 30; recording again on a day replaces its limits.
- `LeafCapacityStore.ForTeam` without waiting, for a Team that is not stored.
- `ForecastFilterRuleService`: the summary and its plural, an empty day range still counts as applied, everything excluded falls back to the unfiltered sample, no stored rules to edit, `ValidateRuleSet`.
- `ForecastRunPlan`: nobody waits, a row waits for every row of the Feature it waits on, a row without a Feature waits for none, a missing Feature WIP is refused and named.
- `ForecastingAnswersToFlowMetrics`: the forecast service is looked up once.
- The run chart DTOs (moved files): size and owning team, tags and additional fields, age anchored only for an open item, one blocked question per item across days, order within a day.

**Accepted survivors**

- `Throughput` line 68, `Order()` to `OrderDescending()`: both sides of the equality and the hash use the same helper, so any fixed order gives the same answers. Equivalent.
- `ForecastFilterRuleService` line 53, the whitespace check: a blank rule set deserializes to nothing, which returns the same null. Equivalent.
- `ForecastFilterRuleService` line 119, `ReferenceEquals` negated: the comparer is only asked about items whose reference ids hash alike, and the string comparison that follows gives the same answer. Equivalent.
- `ForecastFilterRuleService` line 124 to 126, the null checks of the comparer: `Except` never hands it a null item.
- `ForecastFilterRuleService` line 133, `GetHashCode` emptied: equality still decides, only speed changes.
- `ForecastRunPlan` line 183, the early return when nobody waits: a fast path, the general path gives the same empty arrays.
- `LeafCapacityStore` line 84: the message of a programming error that no input reaches. (`ForecastRunPlan` line 170 is the same kind and is now pinned by a test added after the run.)
- `ForecastThroughput` line 22: covered by tests outside the narrowed filter.


## S3, settings from their owner (#6848)

First run 2026-12-11 on `b117bf0f4`: **76.39 %** (`stryker.6848.backend.json`, 25 files), under the 80 % gate.
Kill round: `stryker.6848.kill.backend.json`, only the eight files that still had survivors on lines this slice changed and only the tests that cover them. **77.42 %** on that narrowed set. The narrowed set still holds every untouched line of those files, and most of what is left there is accepted below.

| File | First run | Kill round |
|---|---|---|
| `PortfolioDto.cs` | 25.0 % | 75.0 % (the one survivor is a line this slice did not change) |
| `TeamDto.cs` | 0.0 % | 100 % |
| `PortfoliosController.cs` | 75.0 % | 78.6 % |
| `TeamController.cs` | 60.5 % | 65.8 % |
| `LeafCapacityStore.cs` | 82.6 % | 87.0 % |
| `DefaultSizeGuessStore.cs` | 64.3 % | 92.9 % |
| `DefaultSizeGuess.cs` | 66.7 % | 88.9 % |
| `PortfolioFeatures.cs` | 42.9 % | 57.1 % (the three open mutants are in `Replace`, which this slice did not change) |

**Closed by this pass**

- `PortfolioDto`: the percentile target is reported only where the size is guessed from a percentile, and a missing history gives a range of 0 (`PortfolioDtoTest`).
- `TeamDto`: the Feature WIP, fixed-dates flag, window and Work Item Types come from the capacity record and the Team (`TeamDtoTest`).
- `DefaultSizeGuessStore`: the read for an already loaded Portfolio (record wins, columns while it has none), the read of every Portfolio, setting or keeping whether the size is guessed on a record and on a first save, and staging a new Portfolio from its columns (`DefaultSizeGuessStoreTest`).
- `DefaultSizeGuess.CopiedForNewPortfolio`, and `TakeTheColumnsOf` carrying whether the size is guessed (`DefaultSizeGuessTest`).
- `PortfolioFeatures`: extrapolating and overriding with the default size only where the size is guessed, and only the Features the rule names (`PortfolioFeaturesTest`, new).
- `LeafCapacityStore.StageForNewTeamFromItsColumns` (`LeafCapacityStoreTest`).
- `PortfoliosController.CreatePortfolio`: a size-guess flag that is sent wins over what the connection starts with (`PortfoliosControllerTest`).
- `TeamController.UpdateTeam`: a save that saved no Team, whether it answers not found or saved without running the change, answers not found and reads no capacity (`TeamControllerTest`).

**Accepted survivors**

- `HttpContext?.RequestAborted ?? default`, remove left, in the four controllers (`PortfolioController` 65, 129, 136, 193, 231; `PortfoliosController` 56, 63, 68; `TeamController` 65, 70, 127, 139, 155, 203; `TeamsController` 56, 62, 70, 76): a unit test has no HTTP context, so the token is `default` either way; only a real aborted request tells them apart.
- `ConfigureAwait(false)` to `true` (`PortfolioController` 61, 194, 227; `PortfoliosController` 57, 64; `TeamController` 66; `TeamsController` 57, 63): no observable difference outside a synchronization context.
- `LeafCapacityStore` lines 26 and 32, `held is null ? read : null` to `true ? read : null`: `Answer` ignores the stored Team when a record is held, so the extra read changes nothing a caller sees. Equivalent.
- `TeamController` line 188, `savedTeam is not null && capacity is not null` to `||`: the capacity is read only when the outcome is saved and a Team was saved, so the two are non-null together or null together. Equivalent.
- `DefaultSizeGuessStore` line 69 and `LeafCapacityStore` line 95: the messages of a programming error no input reaches (the update and the answer are closed hierarchies).

**Out of scope: survivors on lines this slice did not change** (checked with `git diff` from the slice base; counted per file in the first run)

| File | Survivors out of scope |
|---|---|
| `PortfolioDto.cs` | 1 (line 20, the Feature list) |
| `TeamSettingDto.cs` | 1 (line 27, the refinement settings) |
| `ForecastRealityCheckController.cs` | 5 (log line and the three filter words; the changed line has no open mutant) |
| `PortfolioExtensions.cs` | 1 (line 106) |
| `TeamExtensions.cs` | 5 (lines 124 to 151) |
| `TeamSettingsChecks.cs` | 6 (lines 29, 78, 79) |
| `PortfolioController.cs` | 5 beyond the accepted ones above (lines 78, 153, 160, 205, 217) |
| `PortfoliosController.cs` | 1 (line 112) |
| `TeamController.cs` | 5 beyond the accepted ones above (lines 94, 164, 167, 195, 237) |
| `TeamsController.cs` | 7 beyond the accepted ones above (lines 123, 126, 148, 164, 183, 184, 195) |
| `ForecastFilterRuleService.cs` | 8, the same ones accepted in the S2 section |
| `ForecastRealityCheckService.cs` | 2 (lines 63, 118; `Append` to `Prepend` is followed by `Order()`) |
| `LeafCapacityView.cs` | 2 (line 17, the rolling days, which this slice did not change) |
| `DefaultSizeGuess.cs` | 1 (line 53, the null guard of `Take`) |
| `PortfolioFeatures.cs` | 3 (lines 28, 30, 35, `Replace`) |

## S4, stored rows say the level of their unit (#6849)

Run 2026-12-12 on `a56202ef3`, kill round on the same commit plus `UnitTypeLossNoticeTest`.

| Run | Score | Tested | Killed | Survived | No coverage | Wall clock | Config |
|---|---|---|---|---|---|---|---|
| First, `perTestInIsolation` | 70.97 % | 31 | 22 | 3 | 6 | 9 min 15 s (coverage capture 6 min 48 s) | `stryker.6849.backend.json` |
| Kill round, `perTest` | **74.19 %** | 31 | 23 | 5 | 3 | 2 min 51 s (coverage capture 20 s) | `stryker.6849.kill.backend.json` |

**On the lines this slice changed: 23 of 25 killed (92 %).** The other six mutants are on lines S4 did not change (below).
The two coverage modes gave the same survivors; the kill round's extra kill is the new test.

**Closed by this pass**

- `UnitTypeLossNotice` line 16, the kind setter's block removed: only the acceptance oracle reached it, and mutation runs leave
  acceptance tests out. `UnitTypeLossNoticeTest` pins Team 1, Portfolio 2, any other kind none (break shown: Team and Portfolio rows fail).

**Accepted survivors**

- `UnitTypeLossNotice` line 10, `storedKind = string.Empty` to another text: the start value never reaches the level, since only the
  setter writes it, and every writer sets the kind. Equivalent.
- `StoredUnitKind` line 36, the text of the `NoLevel` exception: a programming error no stored kind reaches (no coverage).

**Out of scope: lines this slice did not change**

- `RbacGroupMapping` line 9 and `RefreshLog` line 24, string start values of `GroupValue` and `EntityName`.
- `UnitTypeLossNotice` line 27, the start value of `LostType`.
- `StoredUnitKind` line 54, `ignoreCase: false` to `true` in `KindNamedBy`.
- `LevelId` line 13, both conditionals of `Of(unit)` (no coverage in this filter).

**Filter.** The first three attempts filtered on broad words (`Snapshot`, `ApiKey`, `UserPermission`) and Stryker stopped with
"Initial test run could not be completed" each time, while plain `dotnet test` with the same filter passed 521 of 521. The words
also selected classes that start a web host (`JwtBearerTestHost`, `ViewerEmbedTestHost`, the API key scope tests). Narrowed to the 27
unit test classes that cover the changed files, it ran.
