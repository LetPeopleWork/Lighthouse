# Mutation testing — Epic 6474 feature B, slice S1 (one refresh)

Run 2026-11-30 against branch `wip/epic-6474-feature-b-s1` @ `322284317` (S1 at `919346e82` plus the tests below); S1's changes are
`289ecc1d9..HEAD`. Gate is 80 % kill rate on each stack touched.

**The backend gate is not yet met.** Run A measured 78.79 % (26 of 33) on the lines S1 changed in its eight files; its kill round and
run B are still open.

| stack | run | score | tested | killed | survived | timeout | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | first attempt, 20 files, `stryker.6474b.S1.backend.json` | — | — | — | — | — | — | stopped at 27 min, no score |
| Backend | run A, 8 files (Work Items + Portfolio API), all lines | 75.34 % | 511 | 385 | 98 | 0 | 28 | 6 m 31 s |
| Backend | run A, changed lines only | **78.79 %** | 33 | 26 | 7 | 0 | 0 | — |
| Backend | run A kill round | pending | | | | | | |
| Backend | run B, 12 files (Forecasting, context, Portfolio, Teams, unit settings) | pending | | | | | | |
| Frontend | N/A: S1 changed no frontend file | — | — | — | — | — | — | — |

"Changed lines" counts mutants on lines `git diff -U0 289ecc1d9 HEAD` marks as added or changed; Stryker.NET mutates whole files, so the
"all lines" row includes untouched code (`WorkItemService.cs` has 374 mutants, one on an S1 line). Stryker's own "will be tested" was 483,
which is the 511 less the 28 without coverage.

Configs, run from `Lighthouse.Backend/Lighthouse.Backend.Tests/` as
`dotnet stryker --config-file ../../docs/feature/epic-6474-b-one-refresh/mutation/<config> --output <folder>`:
`stryker.6474b.S1.backend.json` (the stopped 20-file attempt), `stryker.6474b.S1.backend.runA.json`.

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
| `PortfolioController.cs:148` | `portfolioForValidation != null` → `== null` | missing test: an update of a stored Portfolio must stage its guess through `IDefaultSizeGuessStore`, an unknown one must not |
| `PortfolioController.cs:150` | the `Stage` call removed | missing test, the same one |
| `PortfoliosController.cs:126` | the `StageForNewPortfolio` call removed | missing test: creating a Portfolio must stage its guess for the new Portfolio |
| `DefaultSizeGuessConfiguration.cs:15` | `ToTable("DefaultSizeGuesses")` removed | missing test: a check of the context model's table name for `DefaultSizeGuess` (the test databases follow the same model, so a renamed table goes unseen) |
| `DefaultSizeGuessConfiguration.cs:17` | `ValueGeneratedNever()` removed | believed equivalent, not verified: the key is also the foreign key to the Portfolio, and EF generates no value for such a key |
| `PortfolioController.cs:150` | `HttpContext?.RequestAborted ?? default` → `default` | equivalent for every test: it changes only whether a client's abort cancels the call; no result differs |
| `PortfolioController.cs:231` | the same on the read path | equivalent, the same reason |

Closing the four missing tests would give 31 of 33 (93.94 %) on run A's changed lines.

### Kill round A

Pending. Survivors to close: the four "missing test" rows above. Re-run only `PortfolioController.cs`, `PortfoliosController.cs` and
`DefaultSizeGuessConfiguration.cs`, with `PortfolioControllerTest`, `PortfoliosControllerTest` and `DefaultSizeGuessStoreTest` (or the class
the model check goes in) in the filter.

## Run B

Pending. Files: `API/ForecastController.cs`, `API/TeamsController.cs`, `Data/LighthouseAppContext.cs`, `Models/Portfolio.cs`, and in
`Modules/Forecasting/` `Adapters/Background/ForecastInputsForgottenAtStartSeeder.cs`, `Adapters/Background/ForecastUpdater.cs`,
`Adapters/Persistence/ForecastInputFingerprintStore.cs`, `Adapters/Startup/ForecastFingerprintSeeder.cs`, `Application/ForecastService.cs`,
`Application/Policies/UnitRefreshRequestedForecastInputsInvalidationHandler.cs`, `Domain/ForecastFingerprint.cs`, plus
`Modules/OrganisationSetup/Application/Units/UnitSettingsService.cs`. Its filter takes the remaining classes of `stryker.6474b.S1.backend.json`
and the three new Forecasting test classes.
