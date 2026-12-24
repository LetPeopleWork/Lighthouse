# Mutation testing, Story 6760

One backend run with Stryker.NET 5.2.0 on 2026-12-24, on the reviewed and examined code. The frontend did not change.
Configuration: `stryker.6760.backend.json`, `perTest`, 3 min 11 s.

**88.51 %** on the code of this Story: 131 of 148 mutants. Stryker prints 17.23 %, because it counts the whole of
`Program.cs`, where 631 mutants outside this Story have no test in the filter. For `Program.cs` the table counts only
the lines that this Story added.

| File | Caught |
|---|---|
| `ConfiguredAddresses.cs` | 67 of 72 |
| `ConfiguredCertificate.cs` | 28 of 32 |
| `DevelopmentCertificate.cs` | 6 of 9 |
| `HostAddresses.cs` | 5 of 5 |
| `HttpsPosture.cs` | 12 of 13 |
| `Program.cs`, added lines | 13 of 17 |

`PublishedKeys.cs` and `AddressChange.cs` had no mutant that ran.

## Gaps closed with tests after the run

Each new test was shown to fail by breaking the code by hand. Stryker was not run again.

- Several HTTPS endpoints are all closed, not only a single one (`HttpsPostureTest`).
- A certificate that is named by its subject in the certificate store counts as configured (`HttpsPostureTest`).
- A folder is refused as a folder, not as a missing permission (`ConfiguredCertificateTest`).

## Survivors left

- `Program.cs`: the call of `ConfigureHttps` itself. The tests call that method directly; the examination and the image
  check in CI start the real application.
- `Program.cs` and `HttpsPosture.cs`: the information line "Using Certificate stored at". It only informs.
- `Program.cs`: `reloadOnChange: false`. The settings are a copy that never changes, so both values do the same.
- `ConfiguredAddresses.cs`: always copying the settings of the web server, also when nothing is closed. The addresses
  stay the same; only later changes of the settings file would go unnoticed.
- `ConfiguredAddresses.cs`: the text used for an endpoint without an address. Such an endpoint is no HTTPS endpoint
  either way.
- `ConfiguredCertificate.cs`: the text for a missing permission. The examination showed it; a test would depend on the
  user that runs it.
- `ConfiguredCertificate.cs`: an empty password told apart from none in the reason.
- `DevelopmentCertificate.cs`: opening the certificate store of the machine, and the exact second a certificate starts
  or ends.
