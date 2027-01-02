# Mutation testing — 6966 part A, slice S4 (item types per level and level defaults over GraphQL)

Run 2027-01-02 against `2d0a1391cd`, changes since `ae46060f73`. Gate is 80 % kill rate on each module, on both stacks.

| module | score | tested | killed | survived or uncovered | timeout |
| --- | --- | --- | --- | --- | --- |
| Backend, Organisation set-up | **83.33 %** | 66 | 55 | 11 | 0 |
| Backend, REST adapter (`API/`) | **94.74 %** | 57 | 54 | 3 | 0 |
| Backend, `Models/` | **96.55 %** | 29 | 28 | 1 | 0 |
| Backend, all together | **90.13 %** | 152 | 137 | 15 | 0 |
| Frontend, `src/modules/organisation` | **100 %** | 100 | 100 | 0 | 0 |
| Frontend, all together | **94.05 %** | 185 | 174 | 11 | 0 |

These are the scores after the kill round. The first run had 133 of 152 on the backend (Organisation set-up 51 of 66,
77.27 %) and 166 of 185 on the frontend (89.73 %). The backend rows combine the full run with the narrow one
(`...backend.killround.json`: `ConnectionRefusal` and `MappedLevelAnswer` only).

Configs: `stryker.6966-A-S4.backend.json`, `stryker.6966-A-S4.backend.killround.json`, `stryker.6966-A-S4.frontend.json`,
`vitest.stryker.6966-A-S4.mutation.ts`.

## Backend

### Closed by this pass
- `MappedLevelAnswer` lines 27 and 28: a connection deleted between the read of its mapping and the read of its defaults
  still answers its levels, without defaults (`ConnectionMappingFieldsTest`).

### Killed only from outside the first filter
- `ConnectionRefusal`, two sentences: by the tests of Story 6967 that save a connection. This slice only moved its try/catch.

### Accepted survivors
- `ConnectionRefusal` lines 10, 14 and 18, two sentences and the space between reasons: written by Story 6967, unchanged here.
- `MappedLevelAnswer` line 27, the order of the offered settings: no reader depends on it.
- `ConnectionMappingChangeFields` lines 59 and 74, `ConnectionMappingFields` lines 33 and 49, `LevelDefaultsRefusals` line 34,
  the message of `_ => throw ...`: it speaks to a developer who adds an outcome without an answer.
- `LevelDefaultsDto` line 26, `LevelDefaultsRefusals` line 20, `LevelDefaultsEdit` line 25, `LevelDefaultValue` lines 27 and 45:
  the null guards of public methods; nothing in the application passes null.
- `EstimationBundle` line 75: older than this slice, which added one method to the file.

### Not tested, because they do not compile
- Conditions with a pattern (`is { } named`, `is LevelDefaultsRead.Found found`): without the match the variable is not set.

## Frontend

### Closed by this pass
- `connectionMappingOperations`: the connection asked for, and which write-back word belongs to which level.
- `levelDefaultsOperations`: a level without defaults, and an estimation that only names its field.

### Accepted survivors
- `connectionAnswers`, four tracker names: the table is typed, so an unknown or empty name does not compile.
- `WorkItemTypesComponent` line 128 and `RemoveItemTypeDialog` line 107: layout.
- `useConnectionMapping` line 41: the API object never changes while the page is open.
- `RemoveItemTypeDialog` line 63, the query key: older than this slice. A wrong key could show the units of another type for
  a moment; the server refuses a removal that confirms the wrong units.

### Left out of the test list
The component tests whose only change is the name of the faked port, and the wizard's renamed line they cover.
