# Mutation testing — 6925 (write-back mappings on Connection mapping)

Run 2026-12-22. Gate is 80 % kill rate on each stack. This file holds the frontend part.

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
