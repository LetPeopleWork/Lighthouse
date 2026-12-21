# Mutation testing — 6750 (the create-connection wizard proposes item types per level; the Levels table marks a level mapped on no connection)

Run 2026-12-21 against lane `lane/story-6750-wizard-types-per-level` @ `cf962f48e` (slice base `f65e80d56`). Gate is 80 % kill rate on both stacks.

| stack | score | tested | killed | survived | timeout | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, first run (Stryker.NET), whole files | **83.89 %** | 571 (515 run + 56 without coverage) | 479 | 36 (+56 no coverage) | 0 | 10 m 06 s |
| Backend, first run, changed lines only | 74.68 % | 79 | 59 | 7 (+13 no coverage) | 0 | same run |
| Backend, kill round (5 files that had changed-line survivors) | **90.24 %**, changed lines **100 %** | 82 | 74 | 4 (+4 no coverage) | 0 | 2 m 05 s |
| Backend, changed lines after the kill round | **98.73 %** | 79 | 78 | 1 | 0 | first run + kill round |
| Frontend, first run (StrykerJS), changed lines and new files | 69.26 % | 257 | 178 | 50 (+29 no coverage) | 0 | 6 m 30 s |
| Frontend, after the kill round (incremental) | **82.10 %** | 257 | 211 | 45 (+1 no coverage) | 0 | 3 m 01 s |

Configs: `stryker.6750.backend.json`, `stryker.6750.backend.killround.json`, `stryker.6750.frontend.json`, `vitest.stryker.mutation.ts`.

The frontend `mutate` list holds only the lines the slice changed (whole files for the three new files), so its score is the changed-line score.

## Backend

Run from `Lighthouse.Backend/Lighthouse.Backend.Tests/`. "Will be tested" was 515 mutants over 21 files, in line with the changed-file set. 499 tests were selected, none of which starts a host or a container.

Filter note: the three classes `StartingTypesAtTheServicePortTest`, `LevelsMappedOnTest` and `ConnectionMappingEditTest` are acceptance classes, but they run at the application-service port on the in-process SQLite harness (no host, no container). They are the only tests that pin the proposals of each tracker, the level-by-level starting types and the mapped-on read, so they are listed under `allowed-slow-classes` and the config check prints OK. Every `API.Integration` class stays out.

First run, per file (killed / survived / no coverage; ignored and compile-error mutants are not scored):

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| ConnectionMappingsController.cs | 19 | 5 | 10 |
| WorkTrackingSystemConnectionDto.cs | 6 | 5 | 2 |
| LevelsController.cs | 61 | 2 | 0 |
| WorkTrackingSystemConnectionController.cs | 84 | 6 | 5 |
| WorkTrackingSystemConnectionsController.cs | 43 | 7 | 4 |
| WorkTrackingSystemConnection.cs | 35 | 4 | 6 |
| ConnectionSaveService.cs | 82 | 1 | 2 |
| ConnectionMappingAdministrationService.cs | 50 | 0 | 17 |
| LevelsInReach.cs | 15 | 1 | 0 |
| OrganisationStructureQuery.cs | 17 | 2 | 1 |
| ConnectionMapping.cs | 48 | 0 | 3 |
| ProposedItemTypes.cs | 14 | 1 | 1 |
| PredefinedAdditionalFieldsSeeder.cs | 5 | 2 | 0 |

Whole-file scoring is dragged down by older code in large files (the controllers, `WorkTrackingSystemConnection`), so the changed lines were scored from `mutation-report.json` too: 74.68 % before the kill round. All 20 undetected mutants on changed lines sat in five files, which the kill round covered.

### Closed by this pass

The kill round (`stryker.6750.backend.killround.json`, the five files with changed-line survivors, the four unit classes below) took the changed lines of those files from 20 undetected mutants to 0:

- `ProposedItemTypesTest` (new, unit): each tracker's proposal per place (Jira Story/Bug then Epic, Azure DevOps User Story/Bug then Feature, ServiceNow Incident on the leaf and nothing above, Linear and CSV nothing), and the refusal text for a tracker without a list. Kills the `ProposedItemTypes` always-Incident mutant and its message mutant.
- `ConnectionMappingsControllerTest`: proposals asked without a tracker or with an unknown one are refused with the HOW text and never reach the mapping; proposals answer each level as number plus types; starting types hand over each level with its types, a missing types list as no types, no levels as no levels, a missing level entry as level 0, and a refused level is named by the one the mapping names, else by the first entry, else 0. Kills all the starting-types and proposals mutants (including `StartingTypesRequest` null-coalescing).
- `OrganisationStructureQueryTest`: before the first upgrade no level is mapped; levels read in their order with connection names in alphabetical order; a level lists only the connections that fill it and have types on it, and a connection without a stored mapping counts by its tracker's defaults. Kills the `OrderBy`, `Order`, block-removal, null-coalescing and `&&` mutants.
- `PredefinedAdditionalFieldsSeederTest`: a failed save logs a warning naming the connection. Kills the removed log statement and its message mutant.

### Accepted survivors

- `WorkTrackingSystemConnection.cs:174` (`field.IsPredefined` forced true in `AdditionalFieldsAsServed`): equivalent. For a stored field that is not predefined, `ResolvedReferenceOf` finds no stored predefined row of the same object and returns `stored.Reference`, which is what the other branch returns.
- After the kill round, in the five re-run files: `ConnectionMappingsController.cs` lines 30, 65, 98, 136 (the text of the "never answers" `InvalidOperationException` messages, unreachable through the public API) and lines 81, 82, 106 (`??` defaults in the older add/remove/copy actions, which the slice did not change; the change-free lines are pinned by the wire contract's host).
- Not on changed lines and left alone: `ConnectionMappingAdministrationService.cs` (17 no-coverage mutants in older write paths, pinned by the port acceptance classes outside this filter and by the host wire contract), the older lines of the two connection controllers and of `WorkTrackingSystemConnectionDto.cs`.

### Not mutated

- `JiraWorkTrackingConnector.cs`: 1 line changed (a call replaced a private method) in a 4,067-line file whose tests are live-tracker tests; the replacement logic itself (`RegisterPredefinedFields`) is mutated in `WorkTrackingSystemConnection.cs`.
- `TrackerIntegrationModule.cs`: service registration only.
- Interfaces, enums and plain records with no logic (`IConnectionMappingAdministration`, `MappingWriteOutcome`, `MappingEditOutcome`, `IOrganisationStructureQuery`, `IPredefinedAdditionalFields`, the two DTO records `LevelMappedOnDto` and `ProposedLevelDto` are included and produced no mutants).

## Frontend

Run from `Lighthouse.Frontend/` with `coverageAnalysis: perTest`, an incremental file under `reports/mutation/`, `disableTypeChecks: false`, `/src-tauri/target` ignored (root-anchored), and `vitest.stryker.mutation.ts` narrowed to the six specs (seven after the kill round) that cover the mutated files. `git status` after both runs showed no leftover mutant in `src/`.

Final per file (incremental run after the kill round):

| file | score | killed | survived | no coverage |
| --- | --- | --- | --- | --- |
| CreateConnectionWizard.tsx (changed lines) | 83.65 % | 87 | 17 | 0 |
| ItemTypesPerLevelStep.tsx | 81.25 % | 78 | 17 | 1 |
| LevelRow.tsx | 60.00 % | 6 | 4 | 0 |
| useLevelsMappedOn.ts | 100 % | 2 | 0 | 0 |
| LevelsBox.tsx (changed lines) | 78.79 % | 26 | 7 | 0 |
| ConnectionMappingService.ts (new methods) | 100 % | 9 | 0 | 0 |
| LevelService.ts (new method) | 100 % | 3 | 0 | 0 |

### Closed by this pass

- `ConnectionMappingService.test.ts` and `LevelService.test.ts`: the three new service methods had no test at all (all 12 mutants without coverage). Now each pins its route, its query or body and the refusal of a malformed answer.
- `CreateConnectionWizard.itemTypesStep.test.tsx`: a type added through the dialog lands on the level it was asked on, closes the dialog and is stored with the others; for Linear and CSV the wizard finishes without storing starting types (kills the guard mutants that would send a null list).
- `LevelRow.test.tsx` (new): a type on both levels shows the warning icon and the warning colour, the others stay plain; Add and the delete icon call back with the type.
- `LevelsBox.mappedOn.test.tsx`: the connection names are asserted as one text joined by a comma, and a level the answer does not list is not marked and does not crash.

### Accepted survivors

- Layout-only mutants (`sx` objects and style strings in `LevelRow`, `LevelsBox`, `ItemTypesPerLevelStep`, 15 of the 46 survivors): jsdom computes no layout, so no test can see them.
- `ItemTypesPerLevelStep.tsx` `sameType` and the duplicate guard in `onAdd` (7 mutants): defensive. The add dialog already refuses a type the level lists in another case (its Add button stays disabled), so the guard cannot be reached through the UI; `AddItemTypeDialog.test.tsx` pins the refusal.
- `CreateConnectionWizard.tsx:302`: the `chosenTypes === null` and `connectionId === null` arms of the guard cannot be reached (the step's Next stays disabled until types are chosen, and a saved connection always has an id).
- `CreateConnectionWizard.tsx:129` (`itemTypesReady` initial value): an effect in the step sets it right away.
- `CreateConnectionWizard.tsx:659`, `694`, `706`: the stage ladder is equivalent in the stages that render each button.
- `CreateConnectionWizard.tsx:700`, `701`: the transient "Validating..." label, which the wizard fixture cannot hold open.
- `ItemTypesPerLevelStep.tsx:48`: the query key content only matters for cache sharing between trackers, not for what is shown (`gcTime: 0`).

### Open survivors, not closed (one kill round used, gate met)

These are real, small gaps, listed so the next change in the area closes them: `CreateConnectionWizard.tsx:187` (picking another tracker clears the types chosen for the first), `311` (a refused starting-types write keeps the saved connection as the draft to retry), `318`/`319` (create with no connection to build, the saving flag), `430`; `ItemTypesPerLevelStep.tsx:61` (ready needs the levels answer), `67`/`70` (the Try again button retries only the read that failed), `109` (types of the step are not marked on both levels).

### Not mutated

Frontend files whose diff is imports or a move only (`AddItemTypeDialog.tsx`, `connectionMappingWords.ts`, `couldNotSave.ts`, `CopyMappingDialog.tsx`, `LevelNamesDialog.tsx`, `RemoveItemTypeDialog.tsx`, `RemoveLevelDialog.tsx`, `UpgradeNotesBox.tsx`, `ConnectionMappingTab.tsx`, `ConnectionMappingLevels.tsx` (a deletion)), the zod models and the mock service provider.
