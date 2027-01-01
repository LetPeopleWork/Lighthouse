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

## S5 (2027-01-01, on 2762cd9ee)

| Module | Score | Mutants | Killed | Survived | No coverage | Time |
|---|---|---|---|---|---|---|
| Tracker integration: the git reader (13 files) | **90.09 %** | 464 | 418 | 41 | 5 | 10 min |
| Tracker integration: reading the cards (8 files) | **92.83 %** | 265 | 246 | 12 | 7 | 4 min |

Configs: `stryker.6980-S5-reader` and `-cards.backend.json`. No frontend file changed in this slice, so there is no frontend run. The scores are those
of the only run: the tests added afterwards were each shown to fail under their own mutation by hand, and Stryker did not run again.

Files below 80 %: `GitCardRepositoryReader` (6 of 8, one gap closed below) and `KanbanAsCodeConnector` (19 of 26, see "Killed only by the acceptance
scenarios" under S1; the lines are the same).

### Closed afterwards

- The reader sets a size limit at all, and the kept headers count against it.
- The size of a kept read is the sum over all its files. The limit of 50 MB for everything that is kept rests on it.
- The connection to the server is given back after a read, also after one that ended early; a stopped read ends.
- The answers 502 and 503.
- Damaged data: a number that is too long, an object whose base is missing, a skipped byte in a list of changes, a tag among the objects.
- A name that is not UTF-8 counts with the length in which it is written. A line that arrives in two pieces is put together.
- A download that ends after the store is closed is not kept.
- Two addresses are the same only with the same token.

### Removed instead of tested

A `Dispose` that the answer already does, clearing a store that is thrown away, a second look for a kept read, and a number format without effect.
One wrong number without effect was corrected: positions in a pack were too high by the length of the checksum.

### Accepted survivors

- **The result is the same:** `CommitDownload` 34, `Delta` 49, 65, 69 and 83, `PackedObjects` 156, 162 and 163, `PacketLines` 90, `ObjectId` 20,
  `RepositoryFolders` 61 and 106.
- **The same refusal comes from one step later:** `PackedObjects` 96, 175, 176 and 190, `RepositoryFolders` 71, `GitConversation` 69.
- **Only for data that git does not write:** `Delta` 80 and `PackedObjects` 184. A tag is never looked up, so its name in `PackedObjects` 251 does not matter.
- **Timing and clean-up:** `GitCardRepositoryReader` 34 and `RecentReads` 66 and 69.
- **Required by the base class and never read:** `GitConversation` 93 to 97.
- **Cannot be reached:** `CardHeaderReader` 131 and the connector, 83 and 111.
- **Proven by an acceptance scenario:** the connector, 51 to 67 and 103, and `KanbanAsCodeReadException` 66.

## S2 (2027-01-01, on 53aee023b)

| Module | Score | Mutants | Killed | Survived | No coverage | Time |
|---|---|---|---|---|---|---|
| Tracker integration (`CardItem`, `KanbanAsCodeConnector`, `LevelReach`, `CardFolder`) | **87.1 %** | 85 | 74 | 2 | 9 | 2 min, both rows |
| Work items (`FeatureDownload`, `LeafItemDownload`, `RefreshFindingsReporter`) | **90.9 %** | 110 | 100 | 4 | 6 | |
| Frontend, changed lines (the field and the picker) | **86.7 %** | 15 | 13 | 2 | 0 | 1.5 min |

Configs: `stryker.6980-S2.backend.json`, `stryker.6980-S2.frontend.json` with `vitest.stryker.6980-S2.mutation.ts`. Whole backend files are mutated, so the
scores include older code.

Of the lines this slice wrote, one mutant survived: leaving out the warning in `FeatureDownload` 56. The acceptance scenario of the levels above kills it,
and this run leaves the acceptance scenarios out; the slice review saw the same break turn two tests red. Before the run, the warning about files whose ID
could be wrong got a test of its own, because the review had found none.

### Accepted

- **Older code outside this slice:** the failed identity scan in both downloads, and a fetch that is skipped when nothing moved. Jira and Azure DevOps use them, not this tracker.
- **Killed only by the acceptance scenarios:** the boards and states in `KanbanAsCodeConnector` 47, 54 and 63, as under S1, and `LevelReach` 43 and 51.
- **Cannot be reached or told apart:** the "no answer is written for" lines, `CardFolder` 83, `RefreshFindingsReporter` 65, and the words of an error for a tracker nobody declared.
- **Frontend:** two IDs nobody reads, as under S1.

## S3 and S4 (2027-01-01, on the code of c6b0f7190 plus one comment)

| Module | Score | Mutants | Killed | Survived | No coverage | Time |
|---|---|---|---|---|---|---|
| Work items (`FeatureDownload`, `LeafItemDownload`, `RefreshFindingsReporter`) | **92.1 %** | 114 | 105 | 3 | 6 | 5 min with the build |
| Git reader (`NewestCommit`, `CommitDownload`), changed for repositories in Azure DevOps | **98.7 %** | 76 | 75 | 1 | 0 | 4 min with the build |
| Frontend (`refreshFindingSentences.ts`, whole file) | **97.5 %** | 122 | 119 | 3 | 0 | 1 min |

Configs: `stryker.6980-S3.backend.json`, `stryker.6980-S3-reader.backend.json`, `stryker.6980-S3.frontend.json` with `vitest.stryker.6980-S3.mutation.ts`.
S4 changed no product code: it only compares the cards with Azure DevOps, so it has no run of its own. The three changed records in `Models` hold no
logic to mutate.

No mutant survived on a line that S3 or the repository fix wrote, so no test was added.

### Accepted

- **Older code outside this slice:** the same lines as under S2 in both downloads and in `RefreshFindingsReporter` 65, and `CommitDownload` 34 as under S5.
- **Frontend, the result is the same:** a missing date, a missing row and an empty list give no sentence and no label either way (lines 125, 142 and 148).

## Fixes after the whole-Story review (2027-01-01, on 4f3ab8786)

| Module | Score | Mutants | Killed | Survived | No coverage | Time |
|---|---|---|---|---|---|---|
| Tracker integration (`KanbanAsCodeConnector`, `OfferedTrackers`) | **94.1 %** | 34 | 32 | 0 | 2 | 5 min with the build |

Config: `stryker.6980-dependencies.backend.json`. It runs the scenarios for cards too. They kill what the runs under S1 and S2 could not reach in this file.

No mutant survived on a line that the fixes wrote, so no test was added.

### Accepted

- **Cannot be reached:** the two "no answer is written for" lines, as under S2.
