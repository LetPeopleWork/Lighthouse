# Mutation testing — 6966 part A, slice S5 (copying a mapping over GraphQL)

Run 2027-01-02 against the code of `990b7caf48`, changes since `1aee55b631`. Gate is 80 % kill rate on each module, on both stacks.

| module | score | tested or uncovered | killed | survived or uncovered | timeout |
| --- | --- | --- | --- | --- | --- |
| Backend, Organisation set-up | **84.51 %** | 71 | 60 | 11 | 0 |
| Backend, REST adapter (`API/`) | **82.35 %** | 34 | 28 | 6 | 0 |
| Backend, all together | **83.81 %** | 105 | 88 | 17 | 0 |
| Frontend, `src/modules/organisation` | **90.70 %** | 43 | 39 | 4 | 0 |
| Frontend, `CopyMappingDialog` | **82.35 %** | 17 | 14 | 3 | 0 |
| Frontend, all together | **88.33 %** | 60 | 53 | 7 | 0 |

These are the scores after the kill round on the controller; its first run had 24 of 34 (70.59 %). On the lines this slice
changed on the backend, one mutant is left, in a message nobody can see (see below).

Configs: `stryker.6966-A-S5.backend.json`, `stryker.6966-A-S5.backend.killround.json`, `stryker.6966-A-S5.frontend.json`,
`vitest.stryker.6966-A-S5.mutation.ts`.

## Backend

### Closed by this pass
- `ConnectionMappingsController` lines 91, 92 and 136: a removal and a copy over REST hand over the type, the versions and the
  confirmed units the request names (`ConnectionMappingsControllerTest`).

### Accepted survivors
- `MappingCopyFields` line 29, `ConnectionMappingChangeFields` lines 73 and 90, `ConnectionMappingAdministrationService` line 85,
  `ConnectionMappingsController` lines 35, 73, 110, 127 and 157, the message of `_ => throw ...`: it speaks to a developer who
  adds an outcome without an answer.
- `ConnectionMappingsController` line 101, the null guard of a public method.
- `ConnectionMappingAdministrationService` lines 240, 314, 328, 361 and 362: older than this slice, which changed only which
  missing connection is named.

## Frontend

### Accepted survivors
- `copyMappingOperations` lines 70 to 72: a refused preview has no preview, so either line alone fails the read, and the dialog
  shows the same sentence. The message is for a developer.
- `CopyMappingDialog` lines 105, 113 and 114: the name of the query, the button held back while a copy runs, and the error
  taken away at the next try. Older than this slice, which changed only whom the dialog asks.
