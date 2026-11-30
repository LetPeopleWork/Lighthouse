# Mutation testing — 6735 S5 (the licence store)

Run 2026-11-30 against the worktree at `d90733c26` (S5 craft) plus its review record. This is the per-slice run of
the AFK `refactor-review-mutation` wrap-up; slices S1 to S4 get theirs in the feature A final gates. The gate is an
80 % kill rate on the backend. The frontend is N/A: S5 changes no frontend file.

| stack | score | tested | killed | survived | no coverage | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | **80.00 %** | 45 (+5 no coverage) | 40 | 5 | 5 | 0 | 4 m 07 s |

Config: `stryker.6735-s5.backend.json`. Its filter selects the Licensing application unit tests and
`LicenseStoreParityOnBothProvidersTests`. The parity test is a container test on SQLite and Postgres, and it is in on
purpose: it is the only test that reaches the store adapter. The live-connector categories are excluded.

## Backend

| file | killed | survived | no coverage | ignored (block already covered) | compile error |
| --- | --- | --- | --- | --- | --- |
| `Modules/Licensing/Adapters/Persistence/LicenseStore.cs` (new) | 5 | 0 | 0 | 5 | 0 |
| `Modules/Licensing/Application/LicenseService.cs` (changed) | 35 | 5 | 5 | 12 | 2 |

Every mutant on the lines S5 wrote is killed. That covers the store adapter, and the overwrite and add-when-empty
path in `LicenseService.StoreAsTheOnlyLicense`.

### Accepted survivors

All ten sit on lines that S5 did not change. They are older gaps in `LicenseService`, recorded here, not fixed in this
slice:

- Line 35, `logger.LogError(...)` statement and string: log output only, no observable behaviour.
- Line 52, `!isValid || licenseInfo == null` → `&&`: no test asks `GetLicenseData`-based callers about a stored licence
  that fails verification. This is a real gap in the older code; it is a candidate for the feature A final refactor's
  test pass.
- Lines 101–102, the optional `valid_from` element: no test imports a licence file without `valid_from`.
- Lines 108–110 and 114–115, the field-extraction strings in `ExtractLicenseInformation`: not covered by the unit tests
  in the filter. They are covered by the licence import acceptance tests, which this run leaves out to stay
  slice-sized.

### Not mutated

`ILicenseStore.cs` is an interface with no mutable code.

# Mutation testing — 6735 feature A final gate (S1 to S4)

Run 2026-11-30 on the frozen feature A code (after the final refactor, the candidate review and EXAMINE), split
per module so each run stays slice-sized. The gate is 80 % on the backend. The frontend is N/A: feature A changes no
frontend file.

| run | config | score | tested | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- | --- |
| OrganisationSetup and UsageData (S1–S3) | `stryker.6735-s1s3-organisationsetup.backend.json` | **91.40 %** | 215 | 202 | 13 | (in survived) | 11 m 03 s |
| TrackerIntegration (S4) | `stryker.6735-s4-trackerintegration.backend.json` | 73.42 % | 72 (+7 no coverage) | 58 | 14 | 7 | 5 m 16 s |
| Kill round: `AppSettingService` and `OAuthService` only | `stryker.6735-killround.backend.json` | **85.47 %** | 112 | 99 | 12 | 5 | 3 m 53 s |

Each run's filter selects the unit tests of the mutated files and the matching SQLite and Postgres parity tests (the
only tests that reach the store adapters). The live-connector categories and the web-host suites are excluded.

**Feature A backend total, after the kill round:** S5 40 of 50, OrganisationSetup 206 of 215, TrackerIntegration 61
of 78, so 307 of 343 = **89.5 %**. TrackerIntegration on its own is 78.2 %. Every one of its remaining survivors
is a log statement, a log string or an exception message (listed below).

## Closed by the kill round (commit bfad1b853, tests only)

- `AppSettingService` lines 80, 142, 199 (`await store.Save()` removed) and 181 (`store.Update(existing)` removed):
  `AppSettingServiceTest` now verifies that `EnsureInstallTimestamp`, `RecordSurveyNudgeAction` and both
  `Update…RefreshSettings` save exactly once and update an existing setting.
- `OAuthService` line 230 (`>` → `>=`): a token that expires exactly at the edge of the refresh window is refreshed.
- `OAuthService` line 257 (dropping `and not UnreadableSecretException`): an unreadable stored secret propagates and
  leaves the credential valid instead of marking it RefreshFailed.
- `OAuthService` lines 359–363: with no `Lighthouse:BaseUrl`, both a missing HTTP context and a request without a host
  throw `InvalidOperationException`.

## Accepted survivors

- `AppSettingStore` line 21, `OptionalFeatureStore` line 11 and `OAuthCredentialStore` line 21: the `Update(...)`
  statement on an entity the context already tracks. EF saves the change either way, so these mutants are
  equivalent.
- `OAuthCredentialStore` line 11, `SingleOrDefault` → `FirstOrDefault`: equivalent. The model declares a unique
  index on `OAuthCredential.WorkTrackingSystemConnectionId`, so two rows for one connection cannot exist.
- `OptionalFeaturesController` line 69, `OAuthService` lines 89–90, 111–112, 155–160 and 171–172, and `UsageDataGate`
  line 151 (`TurnTheDayOverIfItHas()` before a read that turns the day over itself): log output only, or no
  observable effect.
- `BlackoutPeriodService` lines 66, 83, 96, `AppSettingService` line 218 and `OAuthService` lines 190, 216, 222,
  362–363: exception message strings. The tests assert the exception type, not its wording.
- `FeatureOrderingPolicyProvider` line 22 and `DefaultOptionalFeatureApplier` line 12 (no coverage), and
  `AppSettingService` line 126: these lines predate this feature, which changed only the port these classes
  read through. They are covered by acceptance suites this slice-sized run leaves out.

## Not mutated

- `ConnectionHealthService`, `WriteBackService`, `OverTimeFillTarget`, `FeatureRankChangedForecastTriggerHandler` and
  `WorkTrackingSystemConnectionsController`: S4 changed only the type they ask for (`IRepository<X>` →
  `IOAuthCredentialReader` or `IFeatureRepository`). Mutating these large files would test only code this feature
  did not touch. The architecture rules pin the changed lines.
- The port interfaces, and the module and `Program.cs` registrations: no mutable logic. The full suite boots
  them on every web-host test.
