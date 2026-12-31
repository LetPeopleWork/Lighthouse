# Mutation testing: 6980 (Kanban as Code as a tracker in Lighthouse)

Gate: 80 % on each module. One section per slice.

## S1 (2026-12-31, reruns on 36f7a9e6c)

| Module | First run | After the kill round | Mutants | Killed | Survived | No coverage |
|---|---|---|---|---|---|---|
| Tracker integration: the cards (`Domain/Cards`) | 86.0 % | not run again | 300 | 258 | 36 | 6 |
| Tracker integration: the connector and the git reader | 75.2 % | **91.3 %** | 322 | 294 | 17 | 11 |
| Small changes in existing backend files, changed lines only | 62.3 % (33 of 53) | **98.1 %** | 53 | 52 | 1 | 0 |
| Frontend, changed lines: the files that had gaps | 74.0 % | **85.5 %** | 62 | 53 | 9 | 0 |

The first frontend run covered every changed line (104 mutants). The rerun covers only the six files that had gaps, so the 85.5 % is the
weaker part of the frontend, not all of it. Whole files of the third row score 73.8 %, because they hold older code this slice did not touch.

Backend configs: `stryker.6980-S1-cards`, `-connector`, `-connector-from-outside` and `-wiring.backend.json`. Frontend: `stryker.6980-S1.frontend.json` and
`stryker.6980-S1-again.frontend.json`, both with `vitest.stryker.6980-S1.mutation.ts`.

### Killed only by the acceptance scenarios

The connector run leaves the acceptance scenarios out, so these count as "no coverage" there. The run `-connector-from-outside` (first round, two
files) killed them: how a workflow file is listed as a board, the three groups its
states come in, and the comparison in line 104 of the connector that tells a broken workflow file from none.

### Found after the reruns

`SupportsTransitionHistory => false` survived both runs. It would add an invented move at the time of the refresh next to the real one whenever a
card moves between two refreshes. `AMoveBetweenTwoRefreshes_IsKeptOnlyAsTheCardTellsIt` closes it; the break was tried by hand and fails the test.
The table still counts it as open.

### Accepted survivors

- **Cannot be told apart from outside:** `GitCardRepositoryReader` 72 (an empty branch name is never asked for), 40 and 79 (the same files are read),
  `connectionFormRules` 124, `CardFile` 20, `CardFolder` 82, `MoveTime` 27 and 38, `RepositoryFile` 10 and `ConnectionValidationService` 36.
- **Cannot be reached:** the empty value in `CardHeaderReader` 129, `CardHistory` 48, and the "no answer is written for" lines 84 and 112 of the connector.
- **Timing and clean-up:** the two cancellation checks in `GitCardRepositoryReader` (47, 102), the disposals in `GitConversation` 49 and `GitOverHttp`
  67 to 69, the read-only files of Windows (136, 138) and the log line for a folder that could not be deleted (143, 145).
- **The same refusal comes from one step later:** `GitConversation` 65 and 70. `GitCardRepositoryReaderTest` proves the refusal.
- **Wording and order inside a message** in the cards module and in `KanbanAsCodeReadException` 54 (how many digits a time limit shows) and 69 (an acceptance row asserts that sentence).
- **Frontend:** the styling in `BoardInformationDisplay` 131 and 134, a key nobody reads (`DataRetrievalSchemaDefaults` 74, 128), and
  `WorkTrackingSystemConnection` 227 and 228, which no screen uses for this tracker.
