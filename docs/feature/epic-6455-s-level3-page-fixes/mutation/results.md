# Mutation testing — s (level 3 page fixes)

Run 2026-12-18 against `main` after `03a50f644`. Gate is 80 % kill rate on both stacks. Feature base `b5a922ec3`.

| stack | score | tested | killed | survived | no coverage | timeout |
| --- | --- | --- | --- | --- | --- | --- |
| Backend, first run (Stryker.NET) | 75.30 % | 237 | 183 | 51 | 10 | 3 |
| Backend, after one kill round (Stryker.NET) | **80.16 %** | 237 | 195 | 39 | 10 | 3 |
| Frontend (StrykerJS) | **91.30 %** | 115 | 105 | 10 | 0 | 0 |

Configs: `stryker.s.backend.json`, `stryker.s.frontend.json`, `vitest.stryker.s.ts`.

## Backend

Filter: the unit and port test classes of the touched files, plus seven acceptance classes named in `allowed-slow-classes`
(they run in-process on the service-port harness, start no host, and are the only place that pins the item-above-the-Teams
rows, size and create-on-a-level behavior): `UnitSizeOnAnyLevelTest`, `UpperItemTeamsAndSizeTest`, `UnitOnALevelAboveTest`,
`UpperItemDatesAndProgressTest`, `ItemsWithoutParentTest`, `NewPortfolioStartingValueTest`, `FeatureChildItemsShowTheInheritedEstimateTest`.
The first run used only the first two (75.30 %, 8 m 52 s); the second added the other five and the kill-round tests
(78.95 %, 7 m 48 s); the third added tests for the blocked flag (80.16 %). Each ran the full scope, so the scores compare.

| file | killed | survived | no coverage |
| --- | --- | --- | --- |
| FeatureListRowDto.cs | 20 | 1 | 0 |
| UpperItemFacts.cs | 6 | 0 | 0 |
| FeatureListRows.cs | 8 | 1 | 0 |
| FeaturesController.cs | 48 | 8 | 7 |
| UnitController.cs | 15 | 1 | 1 |
| UpperUnitCollectionEndpoints.cs | 26 | 11 | 0 |
| UpperUnitEndpoints.cs | 37 | 11 | 1 |
| UpperItemOutlooks.cs | 27 | 4 | 0 |
| FeatureWorkReader.cs | 11 | 2 | 1 |

### Closed by this pass
- Row work per Team sums every entry (`FeatureListRowsTest`), the row names its readable Portfolios, the list carries its parents.
- A leaf unit's size is not found (`UnitControllerAnyLevelTest`).
- A Feature is blocked when only one of its Portfolios blocks it; only a work item of a Team can be blocked; the row names the Portfolios in the way of a move (`FeaturesControllerTest`).

### Accepted survivors
- `HttpContext?.RequestAborted ?? default` and `.ConfigureAwait(false)` mutants (UpperUnitCollectionEndpoints 50 59 60 71 72 76, UpperUnitEndpoints 58 62 128 131 137 190 191 223 227, FeaturesController 342 347): cancellation-token and awaiter plumbing; no test host sets a token, so the outcome cannot differ.
- UpperItemOutlooks 30, 117, 136, 137 and FeatureWorkReader 13, 33, 44: guards whose removal gives the same answer (every walked parent has a children entry; empty input gives an empty answer; walked sets only matter on a cycle that the cache already stops).
- UpperUnitEndpoints 202 (same connection found either way) and 213 (`Reverse` on a set that is read as a set).
- UnitController 115 and 121, UpperUnitCollectionEndpoints 126 140 142, FeatureListRows 66, FeatureListRowDto 42: reached only through the leaf endpoints or the HTTP binding, which the fast lane does not build; not killed, to be covered where the leaf endpoints get a port test.
- FeaturesController 93, 117, 188-261, 304 left over: old move and ordering code the feature did not change.

### Not mutated
DTO files `FeatureDto.cs` and `PortfolioDto.cs` (a few property lines each, no logic); `IFeatureWorkReader.cs`, `IUpperItemOutlookReader.cs` (interfaces); `UpperItemOutlook.cs` (an 11-line record, generated no mutants).

## Frontend

Scope: the changed lines of each production file (whitespace ignored, the Team wizard and size note followed through their renames),
perTest coverage, 483 tests in the narrowed Vitest config, wall clock about 3 minutes. `git status` shows no tracked change after the run.
A first run that mutated the whole moved blocks of `CreateLeafUnitWizard.tsx`, `ModifyUpperUnitSettings.tsx` and `EditUpperUnit.tsx` scored 62.25 %
(249 mutants), because it counted untouched lines that only moved or re-indented; it is not the gate figure, and the scope was narrowed to the lines the diff changed.

| file | killed | survived |
| --- | --- | --- |
| CreateLeafUnitWizard.tsx | 3 | 0 |
| CreateUpperUnitWizard.tsx | 3 | 0 |
| portfolioAutoSaveBlockers.ts | 14 | 0 |
| UnitSizeNote.tsx | 22 | 2 |
| useCreateWizard.ts | 1 | 0 |
| useFeatureList.ts | 38 | 2 |
| freeLimitSentence.ts, UnitLevel.ts, UnitsOfLevelTable.tsx, UpperUnitDetail.tsx, UpperUnitFeatureList.tsx | 14 | 0 |
| FeatureService.ts, UnitService.ts | 9 | 0 |
| EditUpperUnit.tsx | 1 | 6 |
| ModifyUpperUnitSettings.tsx, CreateWizardShell.tsx | all killed or not mutated at the changed lines | 0 |

### Accepted survivors (no kill round was needed)
- EditUpperUnit.tsx 160 and 180: the save-button state (`isNewUnit || status === "failed"`) and a label fallback; the existing tests render the page in states where both branches look the same. Not killed here; named for the next change that touches the page.
- UnitSizeNote.tsx 20 and 42: an empty-string fallback and an empty style object, no observable text or layout.
- useFeatureList.ts 55 and 63: a refresh-gate condition and an empty-array fallback that the cache layer fills in anyway.
