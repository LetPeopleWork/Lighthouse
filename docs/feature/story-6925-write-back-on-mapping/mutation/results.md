# Mutation testing — 6925 (write-back mappings on Connection mapping)

Run 2026-12-22. Gate is 80 % kill rate on each stack. The backend figures cover the first slice, before its one replace method was split in two.

## Frontend

First run: **78.86 %** (347 of 440; 84 survived, 9 with no coverage, 1 runtime error), below the gate.

These are the figures of that run. No second run was made after the kill round, so no new score is claimed.

| file | first run |
| --- | --- |
| `MappingEditDialog.tsx` | 54 / 99 = 54.55 % |
| `useConnectionWriteBackMappings.ts` | 15 / 19 = 78.95 % |
| `WriteBackMappingsEditor.tsx` | 108 / 136 = 79.41 % |
| `ConnectionMappingLevels.tsx` | 15 / 18 = 83.33 % |
| `ConnectionMappingPanel.tsx` | 45 / 51 = 88.24 % |
| `ConnectionWriteBack.tsx` | 49 / 55 = 89.09 % |
| `ConnectionAdditionalFields.tsx` | 18 / 19 = 94.74 % |
| `WorkTrackingSystemService.ts` | 21 / 21 = 100.00 % |
| `savedOnItsOwn.ts` | 22 / 22 = 100.00 % |

### Closed by this pass

Each new or extended row was seen failing with the line it guards deliberately broken. The breaks were made by hand, one
per behaviour, not one per mutant, so "closed" below is expected, not measured by Stryker.

| area | what a row now proves |
| --- | --- |
| the edit dialog | the stored field, value, type and format are shown; a forecast offers type and format; a change of value or type drops the format; Save waits for a field, for a format (blank is none) and for a running save; the format is sent trimmed, a typed one too; the presets are offered; each level is offered exactly its values |
| the list of a level | the format shows only for a forecast written as text; the empty text only with fields and no mapping; no list without fields; a refusal shows once, in the dialog while it is open; a mapping whose field is gone; a cancelled change is forgotten; two new mappings differ; add, edit and delete wait for a save, a known licence and a tracker that can be written to |
| the block on the tab | a refusal goes away on Cancel and on the next save; a refusal that is not about an old list reads nothing again; "Try again" reads the fields too; a spinner while the fields are on their way; no new read when focus or the network comes back |
| the mapping panel | no copy action without another connection |

Mutant 354 (`mapping.askAgain()` removed after a write) is reported as survived, but the existing row in
`ConnectionMappingTab.states.test.tsx` that adds a refused type fails when that line is removed by hand. No row was added.

The review also asked for a row that had been deleted with the old place of the warning: after a sign-in from the block
whose reload of the connection fails, "Write-back needs more rights." is not shown as current and nothing is left
unhandled. It is back in `ConnectionWriteBack.test.tsx`.

### Accepted survivors

| file, line, mutant id | reason |
| --- | --- |
| `MappingEditDialog.tsx` 60 (21) | initial state that the effect replaces |
| `MappingEditDialog.tsx` 68-72 (33-36, 38) | the reset without a mapping: the dialog is closed then, and the next open sets every value again |
| `MappingEditDialog.tsx` 90 (59) | a block's level never changes while it is on screen |
| `MappingEditDialog.tsx` 106 (71) | equivalent: a Date mapping holds no format to lose |
| `MappingEditDialog.tsx` 116 (90) | equivalent: Save can only be pressed with a mapping |
| `MappingEditDialog.tsx` 131 (100) | equivalent: no mapping has the id 0 |
| `MappingEditDialog.tsx` 140 (108) | a value with no matching choice shows as empty, like no value |
| `WriteBackMappingsEditor.tsx` 73 (166) | text for a stored mapping without a field, which cannot be saved |
| `WriteBackMappingsEditor.tsx` 155, 161, 188 (229, 237, 253) | spacing |
| `ConnectionMappingPanel.tsx` 49, 68 (317, 325) | spacing |
| `ConnectionMappingPanel.tsx` 83 (343) | only reached when a connection is served without its list of fields |
| `ConnectionMappingLevels.tsx` 73, 78 (292, 294) | spacing |
| `ConnectionMappingLevels.tsx` 96 (305) | the only page always passes the write-back block |
| `ConnectionWriteBack.tsx` 72 (392) | a key only tests read |
| `useConnectionWriteBackMappings.ts` 22 (5) | equivalent: the panel is rebuilt for another connection |
| `useConnectionWriteBackMappings.ts` 58 (19) | differs only while another connection's mappings are being saved; a test would pin little |
| `ConnectionAdditionalFields.tsx` 51 (268) | initial state: the question is only drawn once it is set open |

## Backend

One run over whole files with the unit and application-service tests, 8 m 44 s: **72.45 %** (305 of 421). On the lines
this Story changed: **86.30 %** (63 of 73), above the gate. The difference is older code in the shared connection files,
part of whose tests start a web host and were left out of the run.

| file | whole file | changed lines |
| --- | --- | --- |
| `WriteBackMappingsAdministrationService.cs` | 17 / 18 | 17 / 18 |
| `WorkTrackingSystemConnection.cs` | 84 / 112 | 28 / 30 |
| `LevelsInReach.cs` | 15 / 25 | 8 / 9 |
| `WorkTrackingSystemConnectionController.cs` | 65 / 73 | 6 / 6 |
| `WorkTrackingSystemConnectionsController.cs` | 49 / 61 | 2 / 2 |
| `WriteBackMappings.cs` | 33 / 36 | 2 / 2 |
| `ConnectionWriteBackMappingsController.cs` | 0 / 5 | 0 / 5 |
| `ConnectionWriteBackMappingsSaveDto.cs` | 0 / 1 | 0 / 1 |

`ConnectionMappingAdministrationService.cs` (32 / 68), `WorkTrackingSystemConnectionDto.cs` (4 / 11),
`NewAdditionalFieldTargets.cs` (6 / 8) and `MappedLevelDto.cs` (0 / 3) hold no survivor on a changed line.

### Closed by this pass

Two assertions in `ConnectionWriteBackMappingsWireContractTest`, seen failing with their line broken: a mapping sent back
keeps its id, and a save on an old copy is refused with the code `connection-changed-meanwhile`. That class starts a
host, so the run above cannot see it, and no second run was made.

### Accepted survivors on changed lines

| place | reason |
| --- | --- |
| controller 26 | a missing body is refused before the method runs |
| controller 46, 47, 50 | wording of the refusal, and of an error for an answer that never comes |
| service 54 (`startUpdates`) | equivalent: only a moved field starts an update, and this save moves none |
| connection 330 (`id >= 0`) | a field id of 0 is not stored yet and is refused by the other check |
| connection 367 (`onlyOf` left out) | equivalent: every caller that names a level has already put it on each mapping |
| `LevelsInReach.cs` 48 (`First`) | differs only for a level that was removed between two reads |

## Slice S2: only the level right above the Teams writes back

Run 2026-12-22 against `main` @ `0d91b64cf`, config `stryker.6925-s2.backend.json`, `perTest`, about 3 minutes.

| stack | score | mutants | killed | survived | no coverage | changed lines |
| --- | --- | --- | --- | --- | --- | --- |
| Backend | **94.94 %** | 79 | 75 | 3 | 1 | 8 of 8 killed |

Frontend: N/A, the slice changes no frontend file.

`UpperUnitsWriteNothingTest` is in the filter on purpose: it runs in-process on SQLite and is the test that pins the level rule.

Accepted, all on lines the slice did not change: two log texts and one log call (lines 48, 208, 209), and the message of an
exception for a value source that is no forecast (line 380), which no caller can reach.

Not mutated: `WorkTrackingSystemConnection.cs`, whose flag argument became two named methods without a change in behaviour
(scored in slice S1), and `UpperUnitUpdater.cs`, where one call is now awaited.
