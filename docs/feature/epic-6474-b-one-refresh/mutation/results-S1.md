# Mutation testing — Epic 6474 feature B, slice S1 (one refresh)

Run 2026-11-30 against branch `wip/epic-6474-feature-b-s1` @ `322284317` (S1 at `919346e82` plus the tests below); S1's changes are
`289ecc1d9..HEAD`. Gate is 80 % kill rate on each stack touched.

**Run A meets the gate after its kill round:** 90.91 % (30 of 33) on the lines S1 changed in its eight files, up from 78.79 % (26 of
33); the three survivors left are equivalent. Run B was started and stopped at 25 minutes without a score, so S1's
full-scope figure is still open.

| stack | run | score | tested | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first attempt, 20 files, `stryker.6474b.S1.backend.json` | — | — | — | — | — | — | stopped at 27 min, no score |
| Backend | run A, 8 files (Work Items + Portfolio API), all lines | 75.34 % | 511 | 385 | 98 | 0 | 28 | 6 m 31 s |
| Backend | run A, changed lines only | **78.79 %** | 33 | 26 | 7 | 0 | 0 | — |
| Backend | run A kill round, 3 files, all lines (`stryker.6474b.S1.backend.killA.json`) | 73.08 % | 78 | 57 | 17 | 0 | 4 | 2 m 18 s |
| Backend | run A kill round, changed lines only | 75.00 % | 12 | 9 | 3 | 0 | 0 | — |
| Backend | **run A combined, changed lines** (run A's 33, with the kill round's results for its 3 files) | **90.91 %** | 33 | 30 | 3 | 0 | 0 | — |
| Backend | run B, 12 files (Forecasting, context, Portfolio, Teams, unit settings), `stryker.6474b.S1.backend.runB.json` | — | 585 to test | — | — | — | — | stopped at 25 min, no score |
| Frontend | N/A: S1 changed no frontend file | — | — | — | — | — | — | — |

"Changed lines" counts mutants on lines `git diff -U0 289ecc1d9 HEAD` marks as added or changed; Stryker.NET mutates whole files, so the
"all lines" row includes untouched code (`WorkItemService.cs` has 374 mutants, one on an S1 line). Stryker's own "will be tested" was 483,
which is the 511 less the 28 without coverage.

Configs, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file ../../docs/feature/epic-6474-b-one-refresh/mutation/<config> --output <folder>`:
`stryker.6474b.S1.backend.json` (the stopped 20-file attempt), `stryker.6474b.S1.backend.runA.json`, `stryker.6474b.S1.backend.killA.json`.

## Backend

### How the runs were scoped, and why

- **Split in two runs of about ten files.** The first config mutated all 20 changed files against 24 test classes; it was stopped after 27
  minutes without a score, most likely slowed by another session's full suite on the same machine. The host split it: run A takes the Work
  Items files and the Portfolio API, run B the rest.
- **No acceptance suite**, as in feature A: the S1 oracle (`Tests.Acceptance.OneStructure.FeatureLevelSettingsInRecordsTest`) runs for no
  mutant, which is what leaves the controller survivors below. Rule 6 of the backend test-writing guidance asks for it; the coordinator kept
  the precedent's decision for run time.
- **A filter of the eleven unit-test classes that name a mutated type** (plus the two new ones). Classes that name `WorkItemService` only in
  a comment (two ServiceNow connector tests, `FeatureMissingForecastRowTest`, `DeliveryCompletionForecastTest`) and the attribute-only
  `CreateRightsControllerGuardTest` are left out.
- **`coverage-analysis: perTest`**, as in feature A.

### Tests added before run A

Commit `322284317`, five classes, each seen red on one deliberate break of the production line it pins and the line put back:
`DefaultSizeGuessTest`, `ForecastFingerprintTest`, `DefaultSizeGuessStoreTest` (store and seeder, on the service-port harness's database, no
host), `ForecastFingerprintSeederTest`, `UnitRefreshRequestedForecastInputsInvalidationHandlerTest`. The last three cover run B's files.

### Per file, run A

| file | all lines: score / tested / killed / survived / timeout / no cov | changed lines: same |
| --- | --- | --- |
| `API/Helpers/PortfolioExtensions.cs` | 94.44 % / 36 / 34 / 2 / 0 / 0 | — / 0 (S1 lines carry no mutant) |
| `API/PortfolioController.cs` | 67.31 % / 52 / 35 / 13 / 0 / 4 | 20.00 % / 5 / 1 / 4 / 0 / 0 |
| `API/PortfoliosController.cs` | 71.43 % / 21 / 15 / 6 / 0 / 0 | 50.00 % / 2 / 1 / 1 / 0 / 0 |
| `Modules/WorkItems/Adapters/Persistence/DefaultSizeGuessConfiguration.cs` | 60.00 % / 5 / 3 / 2 / 0 / 0 | 60.00 % / 5 / 3 / 2 / 0 / 0 |
| `Modules/WorkItems/Adapters/Persistence/DefaultSizeGuessStore.cs` | 100.00 % / 11 / 11 / 0 / 0 / 0 | 100.00 % / 8 / 8 / 0 / 0 / 0 |
| `Modules/WorkItems/Adapters/Startup/DefaultSizeGuessSeeder.cs` | 100.00 % / 5 / 5 / 0 / 0 / 0 | 100.00 % / 5 / 5 / 0 / 0 / 0 |
| `Modules/WorkItems/Application/WorkItemService.cs` | 73.53 % / 374 / 275 / 75 / 0 / 24 | 100.00 % / 1 / 1 / 0 / 0 / 0 |
| `Modules/WorkItems/Domain/DefaultSizeGuess.cs` | 100.00 % / 7 / 7 / 0 / 0 / 0 | 100.00 % / 7 / 7 / 0 / 0 / 0 |
| **total** | 75.34 % / 511 / 385 / 98 / 0 / 28 | **78.79 % / 33 / 26 / 7 / 0 / 0** |

### Survivors on changed lines, run A

| location | mutation | verdict |
| --- | --- | --- |
| `PortfolioController.cs:148` | `portfolioForValidation != null` → `== null` | killed in kill round A |
| `PortfolioController.cs:150` | the `Stage` call removed | killed in kill round A |
| `PortfoliosController.cs:126` | the `StageForNewPortfolio` call removed | killed in kill round A |
| `DefaultSizeGuessConfiguration.cs:15` | `ToTable("DefaultSizeGuesses")` removed | killed in kill round A |
| `DefaultSizeGuessConfiguration.cs:17` | `ValueGeneratedNever()` removed | equivalent, verified in kill round A: the key is also the foreign key to the Portfolio, and EF's convention gives such a key `ValueGenerated.Never` on its own |
| `PortfolioController.cs:150` | `HttpContext?.RequestAborted ?? default` → `default` | equivalent for every test: it changes only whether a client's abort cancels the call; no result differs |
| `PortfolioController.cs:231` | the same on the read path | equivalent, the same reason |

Kill round A closed the four missing tests: 30 of 33 (90.91 %) on run A's changed lines.

### Kill round A

Run 2026-11-30 @ `d617b7609` with `stryker.6474b.S1.backend.killA.json`: only `PortfolioController.cs`, `PortfoliosController.cs` and
`DefaultSizeGuessConfiguration.cs`, against `PortfolioControllerTest`, `PortfoliosControllerTest`, `DefaultSizeGuessStoreTest` and the new
`DefaultSizeGuessConfigurationTest`; 74 mutants tested, 2 m 18 s. Per changed line: `PortfolioController.cs` 3 of 5 (was 1), `PortfoliosController.cs`
2 of 2 (was 1), `DefaultSizeGuessConfiguration.cs` 4 of 5 (was 3).

Tests added in commit `d617b7609`, each at controller-unit or model level, no host, each seen red on one compiling break of the production line
it pins and the line put back (`git diff` of production empty afterwards):

| test | pins | break that turned it red |
| --- | --- | --- |
| `PortfolioControllerTest.UpdatePortfolio_OfAStoredPortfolio_StagesTheRequestedSizeGuessForThatPortfolio` | an update of a stored Portfolio stages the requested guess for that Portfolio through `IDefaultSizeGuessStore` | line 148 `!= null` → `== null`; line 150 the `Stage` call replaced by `_ = sizeGuess;` |
| `PortfolioControllerTest.UpdatePortfolio_PortfolioNotFound_StagesNoSizeGuess` | an unknown Portfolio stages nothing | line 148 `!= null` → `== null` |
| `PortfoliosControllerTest.CreatePortfolio_StagesTheRequestedSizeGuessForThePortfolioItCreates` | creating a Portfolio stages the requested guess for the Portfolio handed to the lifecycle | line 126 the `StageForNewPortfolio` call replaced by `_ = defaultSizeGuessStore;` |
| `DefaultSizeGuessConfigurationTest.TheGuessIsMappedToTheTableTheMigrationsCreate` | the model maps `DefaultSizeGuess` to the table the SQLite migrations' snapshot names, `DefaultSizeGuesses` | line 15 `ToTable` removed (the model then says `DefaultSizeGuess`) |

**Survivors left, all equivalent:**

- `DefaultSizeGuessConfiguration.cs:17`, `ValueGeneratedNever()` removed. A probe test asserting the key's `ValueGenerated` is `Never`
  stayed green with the line removed: EF's convention generates no value for a primary key that is also a foreign key, so the model is the
  same with or without the call (the migrations' snapshot carries no value-generation annotation for it either). The probe was dropped,
  since it cannot fail on this line. The call stays as a statement of intent.
- `PortfolioController.cs:150` and `:231`, `HttpContext?.RequestAborted ?? default` → `default`. Only the cancellation token differs: the
  store calls are not cancelled when the client aborts. No result, status or stored value differs, and a unit test has no client to abort.
  A test could only pin it by asserting which token the store double received, which pins plumbing rather than behaviour.

## Run B

**Stopped without a score.** Started 2026-11-30 09:51 @ `eb3977426` with `stryker.6474b.S1.backend.runB.json`: the twelve files below,
against 19 unit-test classes (the remaining classes of `stryker.6474b.S1.backend.json` that cover them, plus `ForecastFingerprintTest`,
`ForecastFingerprintSeederTest`, `UnitRefreshRequestedForecastInputsInvalidationHandlerTest` and `UnitSettingsServiceTest`), run A's
exclusion tail (no acceptance suite), `coverage-analysis: perTest`. Stryker built and reported 585 mutants to test at 09:57; it was
stopped at 10:16, 25 minutes in, with no report written. The machine's load average was about 20 during the run (Stryker's own four
test hosts). No `.stryker-tmp-*` folder was left behind, and no production file changed.

A next attempt can split it again: the Forecasting files with their own tests, and the controllers, context, `Portfolio` and
`UnitSettingsService` with theirs.

Files: `API/ForecastController.cs`, `API/TeamsController.cs`, `Data/LighthouseAppContext.cs`, `Models/Portfolio.cs`, and in
`Modules/Forecasting/` `Adapters/Background/ForecastInputsForgottenAtStartSeeder.cs`, `Adapters/Background/ForecastUpdater.cs`,
`Adapters/Persistence/ForecastInputFingerprintStore.cs`, `Adapters/Startup/ForecastFingerprintSeeder.cs`, `Application/ForecastService.cs`,
`Application/Policies/UnitRefreshRequestedForecastInputsInvalidationHandler.cs`, `Domain/ForecastFingerprint.cs`, plus
`Modules/OrganisationSetup/Application/Units/UnitSettingsService.cs`. Its filter takes the remaining classes of `stryker.6474b.S1.backend.json`
and the three new Forecasting test classes.
