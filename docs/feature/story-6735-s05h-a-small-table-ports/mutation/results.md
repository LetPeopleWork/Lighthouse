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
