# Mutation testing: Story 6967, slice S1

Run 2026-12-30 on `73305f185`. The gate is 80 % per changed module. One run per module, as `/mutation-testing` says.

| module | score | killed / counted | wall clock |
| --- | --- | --- | --- |
| Tracker integration (with the two connection controllers and their DTOs) | **87.43 %** | 146 / 167 | 4 m 20 s |
| Access | **82.5 %** | 85 / 103 | shared run with the next row |
| Organisation set-up | **100 %** | 1 / 1 | shared run with the row above |
| Frontend | **92.59 %** (89.81 % before the kill round) | 100 / 108 | 4 m 7 s, then 2 m 9 s |

Configs: `stryker.6967-S1-tracker-integration.backend.json`, `stryker.6967-S1-access-and-organisation.backend.json`,
`stryker.6967-S1.frontend.json` with `vitest.stryker.6967-S1.mutation.ts`.

The backend scores are from before the kill round. The backend was not run again: the one new row was proven by a
deliberate break instead.

## Closed after the first run

| test | what it kills |
| --- | --- |
| `WorkTrackingSystemConnectionDtoTest`: a connection that changed from a sign-in to a token shows no rights of the sign-in it left behind and asks for no consent | `ConnectionSignInState.cs:32`, the granted rights read without asking whether the connection signs in. Proven by that break: the row failed, and passed again once the code was restored |
| `useConnectionDeletion.test.tsx`: two hook tests, one of them for a second delete while the first is on its way | `useConnectionDeletion.ts:35` and `:61` |

## Survivors left, with the reason

**Tracker integration**

- `ConnectionList.cs:33` and `ListedConnectionOption.cs:30`: both ask whether an option is secret, so each hides the
  mutant of the other.
- `ConnectionType.cs:25` is the text of a field description. `DeleteConnectionField.cs:20` and
  `WorkTrackingSystemConnectionController.cs:161` are the texts of exceptions for an outcome that does not exist.
- `ListedConnectionOption.cs:13` and `:15`: default strings that are always overwritten.
- All others are on lines this slice did not write (the two controllers, the DTO and `LevelReach`).

**Access**

- `UnitAccessCheck.cs:58`: `ResolverMember ?? Member`, turned round or cut to its left half. No field in the schema
  has the two differ in a way that matters for the right.
- All others are on lines this slice did not write (`UnitAccessCheck`, `RbacGuardAttribute`).

**Frontend**

- `useConfiguredConnections.ts:81`, `useConnections.ts:17`: whether the list is read again when the window gets the focus.
- `connectionsQuery.ts:3`: the text of the query document. The generated types and the E2E run cover it.
- `ConnectionsSettings.tsx:141`, `useConnectionDeletion.ts:30` and `:32`: dependency arrays of hooks.
- `useConnectionDeletion.ts:26`: a start value that is no id, so it never matches a connection.
- `useConnectionDeletion.ts:47`: `confirm` without an open question. The dialog that calls it exists only with one.
