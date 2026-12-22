# Mutation testing — 6924 (Additional Fields on Connection mapping)

Run 2026-12-22 on `main`. Gate is 80 % kill rate on each stack. This file holds the backend part.

| stack | scope | score | tested | killed | not killed | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, the run | whole files | **80.56 %** | 319 | 257 | 62 | about 9 m 35 s |
| Backend, the run | the Story's lines | **86.27 %** | 102 | 88 | 14 | same |
| Backend, after closing survivors (computed) | whole files | about 82.6 % | 316 | 261 | 55 | not re-run |
| Backend, after closing survivors (computed) | the Story's lines | about 92.9 % | 99 | 92 | 7 | not re-run |

The "computed" rows were not measured by Stryker. Each new row was run against its mutant applied by hand, and two
pieces of code with a survivor were removed, with the three mutants they held.

## The backend run

From `Lighthouse.Backend/Lighthouse.Backend.Tests`, `dotnet stryker` with `stryker.6924.backend.json` of this folder: 17 files
in `mutate`, coverage analysis per test, concurrency 2. `AdditionalFieldsEditTest`, `AdditionalFieldsUpdatesTest` and
`ConnectionAdditionalFieldsWireContractTest` are selected on purpose (`allowed-slow-classes`): the first two drive the
service port, the third pins the two routes. The wall clock is read off the report folder's and the report file's times.

### Per file

| file | whole files | the Story's lines |
| --- | --- | --- |
| `ConnectionAdditionalFieldsController.cs` | 2 / 9 = 22.22 %, below the gate | the same, **below the gate** |
| `WorkTrackingSystemConnectionDto.cs` | 5 / 12 = 41.67 %, below the gate | no mutant |
| `AdditionalFieldDefinition.cs` | 2 / 4 = 50.00 %, below the gate | no mutant |
| `WorkTrackingSystemConnection.cs` | 61 / 84 = 72.62 %, below the gate | 16 / 19 = 84.21 % |
| `WorkTrackingSystemConnectionsController.cs` | 48 / 59 = 81.36 % | 6 / 6 |
| `WorkTrackingSystemConnectionController.cs` | 72 / 80 = 90.00 % | 6 / 6 |
| `AdditionalFieldInUse.cs` | 41 / 45 = 91.11 % | 32 / 36 = 88.89 % |
| `AdditionalFieldsAdministrationService.cs` | 22 / 22 | 22 / 22 |
| `AdditionalFieldsHelper.cs` | 2 / 2 | 2 / 2 |
| `FreeTierAdditionalFields.cs` | 2 / 2 | 2 / 2 |

The connection-validation change for a stored connection was made before this run started and is part of it.

### Closed by this pass

| survivor on the Story's lines | closed by |
| --- | --- |
| `WorkTrackingSystemConnection.cs` 285, the copy's initializer emptied | `CopyWithAdditionalFields_AStoredConnection_CarriesWhatTheTrackerIsAskedWith` (also pins the copied options) |
| `AdditionalFieldInUse.cs` 35, the separator between uses | `Three_uses_are_listed_with_commas_and_a_closing_and` |
| `AdditionalFieldInUse.cs` 38 (`>= 0`) | `A_field_only_a_write_back_mapping_writes_to_is_refused_saying_so` |
| `AdditionalFieldInUse.cs` 38 (`< 0`) and 40 | `An_owners_name_that_opens_the_sentence_stays_as_its_admin_wrote_it` |
| `WorkTrackingSystemConnection.cs` 303, mappings added to the copy | line removed: nothing reads the mappings on the copy |
| `WorkTrackingSystemConnection.cs` 353, predefined or own reference | ternary removed: the resolver already answers an own field with its stored reference, which `AdditionalFieldsAsServed_UserFieldWithTheSameNameAsAPredefinedOne_KeepsItsOwnReference` pins |

### Accepted survivors on the Story's lines

All seven are in `ConnectionAdditionalFieldsController.cs`.

| line | mutant | reason |
| --- | --- | --- |
| 24 | null guard removed | the framework never binds a null body here |
| 42 | code `connection-changed-meanwhile` emptied | nothing reads it: the page treats every 409 without `additional-field-in-use` as changed meanwhile |
| 43, 44 | title and detail of that refusal | the page words it itself |
| 49, 54 | titles of the two other refusals | the page shows the detail |
| 56 | message for an outcome that is never answered (no coverage) | unreachable |

Without these the controller has no mutant left that the Story's tests miss.

### Survivors on older lines

48 of the 62 are on lines this Story did not write: level defaults and write-back rights in
`WorkTrackingSystemConnection.cs`, option merging and secret patching in the two connection controllers, default strings
and the Azure DevOps sign-in branch in the DTOs. They were left as they are.

## Frontend

First run: 80.11 % (447 of 558; 98 survived, 13 with no coverage, 1 runtime error).

The frontend run was not repeated after the kill round, on the maintainer's decision: the gate (80 %) was met at
80.11 % before it, and each new row was seen failing with its mutant applied.

### Closed by this pass

Each new row was seen failing with its mutant applied.

| area | what a row now proves |
| --- | --- |
| the fields block | one heading while loading and when loaded; a 403 says the plan allows no more; the next change drops the old refusal, saves with updates and reads the connections again; a refusal that is no conflict goes away with the dialog |
| the field editor | no `Add Field` on Csv and ServiceNow; the stored values are back after a cancelled edit |
| copy mapping | the dialog closes and the mapping is read again after a copy |
| the connection save | an old check message goes away; only a 403 falls back to the plan sentence and its details show; nothing is checked without a sign-in method |
| the update question | a level with no Team and no Portfolio names none |

`CopyMappingDialog.test.tsx` already proved opening the dialog and offering no source; it was added to the mutation run.

### Code removed because nothing needs it

- the dialog's clearing of its two inputs when it closes (they are filled again on each open)
- the range check on the connection number in the address (an unusable number matches no connection)
- the update question's own saving state (both callers take the question away as soon as it is answered)
- a second clearing of the check details on a conflict

### Accepted survivors

- styling and layout values
- default values of props and of initial state that the first render or an effect replaces
- labels and keys that nothing a user sees depends on
