# Mutation testing: Story 6967, slice S3

Run 2026-12-31 on the slice's reviewed code (`1d1c61a23`). The gate is 80 % per changed module.

| module | score | killed / counted | wall clock |
| --- | --- | --- | --- |
| Organisation set-up (additional fields and write-back mappings) | **90.1 %** (88.7 % in the run) | 64 / 71 | 8 m 31 s |
| Frontend | **84.5 %** (84.0 % in the run) | 169 / 200 | 6 m 56 s |

Configs: `stryker.6967-S3.backend.json`, `stryker.6967-S3.frontend.json` with `vitest.stryker.6967-S3.mutation.ts`.

- The backend report itself says 68.99 % (89 of 129). It also counts 62 mutants in `OrganisationSetupModule.cs`. Four of them are on
  lines of this slice, and all four were killed. The other 58 are registrations this slice did not write; they are left out above.
- The kill round added one test on each stack. Neither run was repeated: each test failed with its line broken by hand and
  passed again once the code was restored. The scores above count these two.
- The frontend config leaves out `CreateConnectionWizard`, `EditConnection`, `OverviewDashboard`, `DemoDataSettings` and the
  connection model file. The slice changed only imports, calls of a hook and types there.

## Closed in the kill round

| test | what it kills |
| --- | --- |
| `WriteBackMappingsEditTest`: an outdated copy is answered as such before what is wrong with its mappings | the early compare of the versions. An older row held it until this slice removed it |
| `writeBackMappingsOperations.test.ts`: reads the mappings of the connection it is asked about | the id that the question carries |

## Survivors left, with the reason

**Organisation set-up**

- `ConnectionChangeFields.cs:36`, `SaveAdditionalFieldsField.cs:30`, `SaveWriteBackMappingsField.cs:38`: the texts of exceptions for an
  outcome that does not exist.
- `ConnectionRefusal.cs:11`, `:15`, `:19`: the texts of refusals. The tests pin the reason, which the screen acts on.
- `WriteBackMappingsAdministrationService.cs:57`: whether a save of mappings may start updates. Updates start only for units whose
  way of reading the tracker changed, and a mapping never changes that.

**Frontend**

- `refusedSave.ts:13`, `:14`, `:17`: an answer that has neither a result nor a refusal. The schema does not send it.
- `additionalFieldsOperations.ts:52`, `:53`, `writeBackMappingsOperations.ts:148`, `:149`: an answer without a connection. The server
  sends the error `not-found` instead.
- `additionalFieldsOperations.ts:74`: a missing id is also not greater than zero, so the second half of the check decides.
- `additionalFieldsOperations.ts:81`, `writeBackMappingsOperations.ts:183`: result and version are missing together or not at all.
- `additionalFieldsOperations.ts:10`, `:25`, `writeBackMappingsOperations.ts:20`, `:37`: the text of an operation. `tsc` checks it against the
  schema through the generated types.
- `useConnectionAdditionalFields.ts:32`, `useConnectionWriteBackMappings.ts:54`, `useConnections.ts:45`: which reads are cancelled or
  reset. The mutant takes all of them, the right one included.
- `useConnectionAdditionalFields.ts:16`, `:18`: reading again on focus and on reconnect. `:24`, `useConnections.ts:47`, `:57`: dependency arrays.
- `writeBackRules.ts:28`: an empty list as start value.
