# Mutation testing: 6926 (the secret on an address change)

Gate: 80 % kill rate per stack the slice touched.

## S1, the refusal in the backend (2026-12-22)

| Stack | Score | Scope |
| --- | --- | --- |
| Backend (Stryker.NET) | **81.76 %** (381 of 466) | 13 whole files, `stryker.6926.backend.json` |
| Frontend | N/A | only an optional field on a type |

The run was made before the last review fix of the slice. The surviving mutants were triaged afterwards. Those that
a user or caller could notice are closed by `ConnectionSaveOptionsTest`, `ConnectionCredentialsFillTest` and new rows
in `AuthenticationMethodSchemaTest`, each shown to fail by putting the change into the code by hand. Stryker was not
run again after that, so the score above is the one before these tests.

## S2, the sign-out on an address change (2026-12-22, on c930243b0)

| Stack | Score | Scope |
| --- | --- | --- |
| Backend (Stryker.NET) | **84.98 %** (181 of 213) | 6 whole files, `stryker.6926-s2.backend.json` |
| Frontend | N/A | no frontend file changed |

None of the 32 survivors is on a line this slice wrote. They are display names and defaults of the sign-in options, the
background health sweep, whose tests start a host and are left out of the filter, and log texts.

Not mutated: `JiraWorkTrackingConnector.cs` (seven changed lines in a file of over 3,000). The requests it sends before
and after a sign-out are pinned by `ChangedAddressSignsOutTest` and `JiraWorkTrackingConnectorAuthDelegationTest`.

## S3, the connection page (2026-12-22, on feeb8f07c)

| Stack | Score | Scope |
| --- | --- | --- |
| Frontend (StrykerJS) | **93.21 %** (247 of 265) | two whole files and the changed lines of three, `stryker.6926.frontend.json` |
| Backend | N/A | no backend file changed |

Closed afterwards by `connectionSecretFields.test.tsx`, each shown to fail by hand: a password is hidden while it is typed,
on the page and in the create wizard, and a connection without a name cannot be saved. Stryker was not run again.

Accepted: spacing and column widths; optional chaining on a method that is always there once a field shows; an empty
placeholder; forgetting the loaded sign-in when the page starts empty, which nothing on the page can tell apart; and
discarding a draft when there is none.
