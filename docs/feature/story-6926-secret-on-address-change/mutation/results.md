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
