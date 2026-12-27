# Mutation testing: verified backups (Story 6758, 2026-12-27)

The gate is 80 % per stack. One run over both slices and the fix for large backups, on frozen code (`310d15178`), then one
kill round with the tests below. The kill round changed no production code.

| Stack | Run | Score | Tested | Killed | Survived | No coverage | Wall clock |
|---|---|---|---|---|---|---|---|
| Backend (Stryker.NET 5.2.0) | First, 7 files | 85.66 % | 251 | 215 | 34 | 2 | 10 m 42 s |
| Backend | After the kill round | **86.06 %** | 251 | 216 | 33 | 2 | 3 m 23 s |
| Frontend (StrykerJS) | First, 4 files | 82.11 % | 95 | 78 | 15 | 2 | 50 s |
| Frontend | After the kill round | **92.63 %** | 95 | 88 | 6 | 1 | 18 s |

On the backend lines this Story changed (`git diff -U0 3a4e5aec2`): 95.56 % in the first run (129 of 135), 96.30 % after the
kill round (130 of 135). `BackupHeader`, `BackupKeys`, `SealedBackupFile`, `SealedSegments`, `OldBackupFile` and
`DatabaseManagementController` have no survivor left.

The backend kill round ran only `OldBackupFile.cs` (10 of 10), so its row is the first run plus the one mutant it killed.
One mutant of `DatabaseManagementService.cs` did not compile. It was not tested and counts for nothing.

Configs: `stryker.6758.backend.json`, `stryker.6758.kill-round.backend.json`, `stryker.6758.frontend.json` and
`vitest.stryker.mutation.ts` (copied into `Lighthouse.Frontend` for a run). The host-free scenarios under
`Tests.Acceptance.DatabaseManagement` are in the backend filter, and in `allowed-slow-classes`, because they are the proof
of what a changed backup does. They start no web host.

## Closed by the kill round

| Test | What nothing noticed before |
|---|---|
| `DatabaseManagementSettingsBetweenRestores.test.tsx`, first test | The form kept the file and the password after a restore; the success message stayed above the next failure |
| The same file, second test | The last error stayed, and the reason of a question was shown as an error too |
| The same file, third test | A failed restore without a reason showed an empty message |
| `OldBackupFileTest` | A damaged old backup gave another message than the one about password or file |

## Survivors that stay

| Where | Why |
|---|---|
| `DatabaseManagementService`, 30 on log lines | Wording or presence of a log entry. Two are on a line of this Story (237) |
| `DatabaseManagementService` 229, 312, 335, 339 | An exception for a case that cannot happen, the format of an operation id, a fallback version, the name of the working folder |
| `DatabaseManagementService` 378 | The opened archive is deleted early. The whole working folder is deleted at the end anyway, and a test checks that |
| `DatabaseManagementService` 400 | Differs only for an archive with the same entry twice. Lighthouse does not write one |
| `DatabaseManagementSettings` 108, 166, 190 | The text for a failure that is not an `Error`. The service always throws one |
| `DatabaseManagementSettings` 132 (2) | Equivalent on the page: the button is disabled without a file and a password |
| `DatabaseManagementSettings` 162 | Equivalent: the file field is always there |
| `RestoreQuestionDialog` 38 | Spacing |
