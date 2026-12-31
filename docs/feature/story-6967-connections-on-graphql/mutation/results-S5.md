# Mutation testing: Story 6967, slice S5

Run 2026-12-31 on the slice's reviewed code. The gate is 80 % per changed module.

| module | score | killed / counted | wall clock |
| --- | --- | --- | --- |
| Backend (sign-in, connection health) | **100 %** | 6 / 6 | 2 m 33 s |
| Frontend | **90.9 %** | 70 / 77 | 46 s |

Configs: `stryker.6967-S5.backend.json`, `stryker.6967-S5.frontend.json` with `vitest.stryker.6967-S5.mutation.ts`.

- The REST controllers only got the deprecation mark, so they are not mutated. `CreateConnectionWizard.tsx` changed in one call and is
  left out, as in the slices before.
- Eleven backend mutants did not compile, so Stryker never tested them. They all sit on the four branches of the new fields. Those
  branches were broken by hand instead, see below.

## Closed in the kill round

| test | what it holds |
| --- | --- |
| `useOAuthSignIn.test.ts`: when the sign-in cannot start and there is no text for that, hands the failure on and shows nothing | the form that has no sentence for a failed start shows no empty message |
| `signInOperations.test.ts` (new) | the sentence the create form shows without Premium stays word for word |

Both were seen failing on a deliberate break. They kill three of the seven mutants left; the frontend was not run again.

## Broken by hand, because Stryker could not compile the mutants

| break | what failed |
| --- | --- |
| a connection nobody observed gets a time | the row of the health list, and the list after a test |
| testing a missing connection fails without a reason | `A_connection_that_does_not_exist_is_not_found(TestingAConnection)` |
| the refusal to start a sign-in is dropped | "Without Premium no sign-in is started" |
| the refusal to end a sign-in is ignored | "Without Premium a sign-in is not ended" |

## Survivors left, with the reason

- `useOAuthSignIn.ts:51`: the message is cleared at the start of every sign-in already.
- `useTaskManagerPopover.ts:113`, `:205`: dependency arrays. The services never change while the app runs.
- `connectionHealthOperations.ts:13`: the text of an operation. `tsc` checks it against the schema through the generated types.
