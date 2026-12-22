# Mutation testing — 6923 (Level defaults)

Runs 2026-12-21 and 2026-12-22 against `lane/story-6923-level-defaults`; "changed lines" are those of
`git diff -U0 d8521d1b1 HEAD`. Gate is 80 % kill rate on each stack.

| stack | scope | score | tested | killed | not killed | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, all runs together | whole files | **81.80 %** | 577 | 472 | 105 | see runs |
| Backend, all runs together | changed lines | **85.33 %** | 225 | 192 | 33 | see runs |
| Backend, all runs together | changed lines without the 21 null-argument guards | 94.12 % | 204 | 192 | 12 | see runs |
| Frontend, first run | changed ranges, two new files whole | 60.54 % | 294 | 178 | 116 | 6 m 45 s |
| Frontend, after the kill round | same, plus the lines of the connection-page fix | **88.82 %** | 322 | 286 | 36 | 8 m 46 s |

"All runs together" counts a mutant as killed when any run killed it: no single run holds every file, and the kill round
is narrowed to the files that still had survivors. Every frontend range is a changed one, so the frontend has one figure.

## The backend runs

Each ran from `Lighthouse.Backend/Lighthouse.Backend.Tests` as `dotnet stryker --config-file <config>`.

| run | config | whole files | changed lines | wall clock |
| --- | --- | --- | --- | --- |
| 1 level defaults | `stryker.6923.backend.leveldefaults.json` | 65 / 106 = 61.32 % | same | about 7 m |
| 2 connections | `stryker.6923.backend.connections.json` | 153 / 188 = 81.38 % | 40 / 42 = 95.24 % | about 13 m |
| 3 models and API | `stryker.6923.backend.models-api.json` | 168 / 283 = 59.36 % | 27 / 77 = 35.06 % | 9 m 46 s |
| 4 kill round | `stryker.6923.backend.killround.json` | 186 / 241 = 77.18 % | 125 / 162 = 77.16 % | 9 m 32 s |
| 5 kill round, two files again | run 4's config with `mutate` cut to the two files | 32 / 33 = 96.97 % | same | 4 m 02 s |

The wall clocks of runs 1 and 2 are read off the report files' times.

- Run 4 mutated 13 files, those of runs 1 and 3 with changed-line survivors worth a test: `LevelDefaultValue`,
  `LevelDefaultsAdministrationService`, `LevelDefaultsEdit`, `LevelInEdit`, `SharedSettingCatalogue`, `LevelDefaultsSeeder`,
  `LevelDefaults`, `LevelDefaultsDto`, `LevelDefaultsSaveDto`, `MappedLevelDto`, `LevelDefaultsRefusals`,
  `ConnectionMappingsController` and `WorkTrackingSystemConnection`. It stays below 80 % because these files hold most of the
  null-argument guards, and because its narrower filter misses two setters (`WorkTrackingSystemConnection.cs` 146, 168) that run 3 kills.
- Run 5 mutated only `LevelDefaultsDto.cs` and `LevelDefaultsSaveDto.cs`, after three more tests for writing and reading them.
  Its 96.97 % speaks for these two files and no other.

### Is the gate met for every file?

For the backend as a whole yes, for every scope and file no. Before is the first run of the scope; after counts a mutant as
killed when any run killed it. Runs 1 and 3 were not repeated in full with the new tests.

| scope | whole files before | after | changed lines before | after |
| --- | --- | --- | --- | --- |
| 1 level defaults | 61.32 % | **84 / 106 = 79.25 %, below the gate** | 61.32 % | **79.25 %, below the gate** |
| 2 connections | 81.38 % | 81.38 % (nothing added) | 95.24 % | 95.24 % |
| 3 models and API | 59.36 % | 235 / 283 = 83.04 % | 35.06 % | 68 / 77 = 88.31 % |

Scope 1 misses by one mutant. Of its 22 survivors 12 are null-argument guards, 5 are log lines and their texts and 5 are
equivalent; without the guards it is 84 / 94 = 89.36 %. A test for them would pin nothing a user or an operator relies on.

Files below 80 %:

| file | whole | changed lines | what is left |
| --- | --- | --- | --- |
| `LevelDefaultsFromTheKind.cs` | 3 / 7 | same | four guards |
| `SharedSettingCatalogue.cs` | 13 / 20 | same | three guards, four equivalent |
| `LevelDefaultsAdministrationService.cs` | 14 / 19 | same | a guard, three on a log line, one equivalent |
| `LevelDefaultsSeeder.cs` | 7 / 9 | same | two on a log line |
| `LevelDefaultsRefusals.cs` | 2 / 4 | same | a guard, one unreachable message |
| `ConnectionMappingDto.cs` | 0 / 1 | same | a guard, the only mutant |
| `ConnectionMappingsController.cs` | 28 / 38 | 2 / 4 | a guard, one unreachable message, eight older |
| `UnitOnItsConnection.cs` | 8 / 14 | no mutant | six older |
| `OrganisationSetupModule.cs` | 20 / 47 | 3 / 3 | 27 older service registrations |

`LevelDefaultsEditTest`, `AFieldInUseCannotBeRemovedTest` and `LevelDefaultsUpgradeTest` are acceptance classes selected on
purpose (`allowed-slow-classes`): they pin the feature through its service port and start no host.

### Changed lines per file, all runs together

| file | killed / tested | file | killed / tested |
| --- | --- | --- | --- |
| `LevelDefaultsDto.cs` | 18 / 19 | `LevelDefaultValue.cs` | 15 / 17 |
| `LevelDefaultsSaveDto.cs` | 14 / 14 | `LevelDefaultsAdministrationService.cs` | 14 / 19 |
| `MappedLevelDto.cs` | 3 / 3 | `LevelDefaultsEdit.cs` | 9 / 10 |
| `ConnectionMappingDto.cs` | 0 / 1 | `LevelDefaultsFromTheKind.cs` | 3 / 7 |
| `LevelDefaultsRefusals.cs` | 2 / 4 | `LevelInEdit.cs` | 9 / 10 |
| `ConnectionMappingsController.cs` | 2 / 4 | `SharedSettingCatalogue.cs` | 13 / 20 |
| `LevelDefaults.cs`, `StoredLevelDefaults.cs` | 14 / 14 | `LevelDefaultsSeeder.cs` | 7 / 9 |
| `ParentSources.cs` | 8 / 9 | `FetchShapeWatch.cs`, `DefaultsNamingFields.cs` | 13 / 15 |
| `WorkTrackingSystemConnection.cs` | 21 / 23 | the other files under `Connections`, `Structure` and the module | 27 / 27 |

### Closed by this pass

- `LevelDefaultValueTest`: `LevelDefaultValue.cs` 22, 38, 39, 48, 55, 70. Stored parent sources keep their order,
  one unknown field in a list refuses the list, and a value of another setting's shape is never applied.
- `LevelDefaultsEditOrderTest`: `LevelDefaultsEdit.cs` 15, `LevelInEdit.cs` 43-46. Refusals come in the order the settings are shown.
- `SharedSettingCatalogueTest`: `SharedSettingCatalogue.cs` 38.
- `LevelDefaultsAdministrationServiceTest`: `LevelDefaultsAdministrationService.cs` 91, 98.
- `LevelDefaultsTest`: `LevelDefaults.cs` 18, 22. `LevelDefaultsSeederTest`: `LevelDefaultsSeeder.cs` 48, the warning.
- `LevelDefaultsDtoTest`: `LevelDefaultsDto.cs` 46, 47, 58-64, 72, 79-81, 88, 89, 97, 100, 116 and `LevelDefaultsSaveDto.cs` 27, 28, 50,
  51, 59-63. A setting left out is told apart from one sent as null, and what is written is read back the same.
- `ConnectionMappingsControllerLevelDefaultsTest`: `ConnectionMappingsController.cs` 94, `LevelDefaultsRefusals.cs` 24, 25,
  `MappedLevelDto.cs` 21.
- `WorkTrackingSystemConnectionTest`: `WorkTrackingSystemConnection.cs` 181, 222. Both Portfolio setters move the level's defaults.

### Accepted survivors on changed lines

- 21 × `ArgumentNullException.ThrowIfNull` removed: guards against a caller that breaks the non-null contract the compiler
  already checks. `LevelDefaultValue.cs` 19, 37; `LevelDefaultsAdministrationService.cs` 34; `LevelDefaultsEdit.cs` 14;
  `LevelDefaultsFromTheKind.cs` 19, 20, 29, 30; `LevelInEdit.cs` 35; `SharedSettingCatalogue.cs` 20, 27, 34; `DefaultsNamingFields.cs` 13;
  `FetchShapeWatch.cs` 50; `ParentSources.cs` 21; `WorkTrackingSystemConnection.cs` 50, 66; `ConnectionMappingsController.cs` 93;
  `ConnectionMappingDto.cs` 14; `LevelDefaultsDto.cs` 26; `LevelDefaultsRefusals.cs` 20.
- `LevelDefaultsAdministrationService.cs` 72, 73, 76 and `LevelDefaultsSeeder.cs` 43 (two): information log lines and their text.
- `LevelDefaultsAdministrationService.cs` 63: `Update` on the connection store. Equivalent: the connection comes back tracked, so
  the save writes it anyway.
- `SharedSettingCatalogue.cs` 53, 54 (four): the leaf or above-the-leaf choice for parent sources and estimation. Equivalent
  today: no tracker supports one of the pair without the other.
- `ConnectionMappingsController.cs` 102, `LevelDefaultsRefusals.cs` 34: messages of switch arms no outcome reaches.

### Survivors on older lines

These 72 mutants sit on lines this Story did not change. They were left alone and are not judged as equivalent, only as out of scope.

- `OrganisationSetupModule.cs` 19-30, 32-36, 40, 42, 43, 55-57, 67, 69-71 (27): service registrations. The filter starts no host, and a
  missing one stops the application at start.
- `WorkTrackingSystemConnectionController.cs` 130, 131, 135, 136 (deleting a connection), 149, 152 (removing an option), 301-317
  (write-back mappings), 349-353 (predefined fields): 16.
- `ConnectionMappingsController.cs` 33, 68, 118, 156 (unreachable messages) and 84, 85, 126 (defaults for parts a request leaves out): 8.
- `UnitOnItsConnection.cs` 11, 16-18: a guard and the wording of a programming error: 6.
- `WorkTrackingSystemConnection.cs` 17, 31, 296, 318, 343: 9.
- `ConnectionSaveService.cs` 90, 195: 3. `LevelAdministrationService.cs` 81, 83, 93: 3.

## Frontend

Command, from `Lighthouse.Frontend`: `pnpm exec stryker run --force <config>`. Config: `stryker.6923.frontend.json` with `vitest.stryker.mutation.ts` (the copy in `Lighthouse.Frontend/` is gitignored). The
recorded run is forced, without the incremental file. The connection-page fix of this pass (`whatASaveAsks.ts` whole and
`useConnectionSave.ts` 100-119) is part of it.

| file | killed / tested | file | killed / tested |
| --- | --- | --- | --- |
| `LevelDefaultsBlock.tsx` (whole) | 147 / 168 | `ModifyConnectionSettings.tsx` | 4 / 7 |
| `levelDefaultsEdit.ts` (whole) | 82 / 85 | `useConnectionSave.ts` | 3 / 6 |
| `ConnectionMappingLevels.tsx` | 7 / 7 | `whatASaveAsks.ts` (whole) | 21 / 22 |
| `ConnectionMappingTab.tsx` | 6 / 11 | `ConnectionMappingService.ts` | 8 / 8 |
| `ConnectionDefaultFieldSelect.tsx` | 3 / 3 | `ParentSourcesSetting.tsx`, `settingsAreas.ts` | 5 / 5 |

### Closed by this pass

- `LevelDefaultsBlock.editing.test.tsx`: `LevelDefaultsBlock.tsx` 47, 51-54, 82-92 (what the question says per setting and level),
  97-105, 214-222 (the estimation editor, from nothing and part by part), 110, 113 (refusal texts), 148 (the tip's words), 169, 170
  (Cancel), 177 (the old refusal goes with the next save), 187 (only a list of several is counted), 192, 193, 265, 302, 312.
- `levelDefaultsEdit.edges.test.ts`: `levelDefaultsEdit.ts` 38, 44, 46, 55, 66, 70, 81, 82, 95-98, 110.
- `ConnectionMappingTab.test.tsx`: `ConnectionMappingTab.tsx` 103, 104 (the connection's own fields are offered) and
  `ConnectionMappingLevels.tsx` 79 (no block for a level without defaults).
- `ModifyConnectionSettings.mappingLink.test.tsx`: `ModifyConnectionSettings.tsx` 432, no link while a connection is created.
- `ConnectionDefaultFieldSelect.followedNone.test.tsx`: `ConnectionDefaultFieldSelect.tsx` 96.
- `ConnectionMappingService.test.ts`: `ConnectionMappingService.ts` 198-202, the route and body of a save.

### Accepted survivors

- `LevelDefaultsBlock.tsx` 247, 249, 259, 274, 283, 314 and `ModifyConnectionSettings.tsx` 556: spacing and layout only.
- `LevelDefaultsBlock.tsx` 276: the key of the dimmed row's test marker.
- `LevelDefaultsBlock.tsx` 161 and 171: each clears the refusal, so either one alone gives the same screen.
- `LevelDefaultsBlock.tsx` 88, 164, 205, 210, 230: equivalent. The question treats any other reason as `"defaults"`; a row exists only
  where the level has defaults; any owner but `"Portfolio"` reads as a Team; the tip of parent sources is asked for by the
  same name; an unknown choice shows as empty.
- `LevelDefaultsBlock.tsx` 123, 193: the default tracker and the optional `onSaved`. The tab always passes both.
- `levelDefaultsEdit.ts` 28, 44, 95: the default word for a Feature (the block always passes the instance's word), a field that is
  undefined although the row is only shown when it is there, and a filler that differs from every real list either way.
- `ConnectionMappingTab.tsx` 104: the empty list for a connection without fields, which the server always sends.
- `ConnectionMappingTab.tsx` 179 (four): equivalent. A number that names no connection opens the first one, as no number does.
- `ModifyConnectionSettings.tsx` 432 (two): equivalent. An existing connection always has an id once it is loaded.
- `useConnectionSave.ts` 106, 107: older lines inside the mutated range, a guard and the clearing of the last validation message.
- `whatASaveAsks.ts` 13: the separator between fields. Every entry is JSON, so joining without one stays unambiguous.

## Not mutated

- Migrations and model snapshots of both database providers: generated.
- `LighthouseAppContext.cs`: the table and column mapping of the level defaults, which only a database test can judge.

## Learned for the next run

A frontend spec that provokes an unhandled failure on purpose crashes StrykerJS in its dry run ("Cannot convert object to
primitive value"). The mutation vitest config needs the same `onUnhandledError` as `vitest.config.ts`.
