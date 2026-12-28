# Story 6758: backups use a random salt and are verified before restore

Delivered 2026-12-27 in two slices. A new backup has its own random salt, and Lighthouse checks the whole file before a restore
changes anything. A wrong password, a changed or damaged file and a file from a newer version each get their own message. A backup
made by an older version cannot be verified, so Lighthouse asks before it restores one. Two older faults were fixed on the way.

## What was delivered

| Part | What | Main commits |
|---|---|---|
| S1 | The new backup format, and the check before a restore | `b5eb7bee1`, `1e85470ea`, `59ec64ef0` |
| S2 | The question before an old backup is restored | `f9f6765f9`, `c5b8a1f97`, `24dae7150` |
| Large backups | A backup of up to 512 MB can be restored; above 128 MB it was refused | `6f2982f47` |
| SQLite locks | A backup no longer takes the locks from the running server | `a786d8213` |
| Tests | Shared set-up, the command that shows backups from outside, the gaps mutation testing found | `366d8f64d`, `0b60ef3d0`, `b723d3df0` |

Decisions M1 to M8, D1 onwards and V1 to V5 are in the feature's `feature-delta.md`. ADR-019 holds the format, ADR-286 how SQLite
is copied.

The whole-candidate review accepted the feature and, in a second round, the fix for large backups. EXAMINE met all ten
expectations on a running Lighthouse, and the maintainer tried the screens by hand. EXAMINE ran before the two fixes; each was
checked on a running Lighthouse of its own. CI is green up to `1c8d54a9d`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Audited, no departure. M2: AES-256-GCM with a 256-bit key from the password, no public key. M3: old backups still restore, an older version refuses a new one. M4: the question with "Restore anyway". M5, M7: three separate messages. M6: no password rule, 600,000 rounds per guess, and the documentation advises a long password. M8: the dialog stays open while a restore runs. V1: built as sketched. V2, V3: followed. V4: `main` was merged, never rebased. The full suites were left out of the push of `1c8d54a9d` on the maintainer's word. V5: both slices are on `main` for the same release. Both older faults: fixed here, no Bug |
| Docs prose | Done: `docs/settings/databasemanagement.md` (messages, old backups, the long password, the size limit and the one of a reverse proxy, and that a SQLite backup is one file) |
| Screenshots | N/A, because the page looks as before; the question appears only during a restore and has no picture |
| Demo data | N/A, because a backup holds whatever the installation holds |
| Website assets | N/A, because no picture changed |
| Clients (CLI, MCP) | N/A, because neither client calls backup or restore |
| Context map, `ARCHITECTURE.md` | Done: `ARCHITECTURE.md` (ADR-019, ADR-286) says what shipped. ADR-270 needs no change: backups stay in the platform lane, and no context, term or event is new. The security self-assessment in `docs/compliance` names the new protection |
| Usage-data event | N/A, because this protects a file and is not a feature somebody chooses; how often a restore is refused would tell about an installation's incidents |
| Expensive tests in the area | See the table below |
| Mutation | Backend 86.06 % (96.30 % on changed lines), frontend 92.63 %, see `mutation/results.md`. `SqliteDatabaseManagementProvider.cs` was changed after that run and has no score of its own (maintainer, 2026-12-27: the gate is met). Its two new tests failed before the fix and pass with it |
| Release notes | N/A; written at /release |

| Test | Outcome |
|---|---|
| `Story6084HistoryFillAlwaysOnTest` (starts a host) | The 4 restore rows and the clear row moved to `RestoreAndClearLeaveNoHistoryFillSettingTest`, which starts no host: about 18 s before, 6.4 s now. The other 7 rows are not about backups and stay on `HostUsersStillToMove` |
| `DatabaseManagementCompatibilityTest` | Deleted: it decrypted with its own copy of the code. `BackupsFromMarch2026StillRestoreTest` restores the same files through the product |
| `DatabaseManagementSettings.test.tsx` | 3.4 s before, 2.1 s now; the rules moved to `restoreQuestion.test.ts`. `DatabaseManagementSettingsBetweenRestores.test.tsx` is new, 0.9 s |
| The other classes on the list | Stay: they start no host |

## Knowingly open

- Not tried: Windows, macOS, and a file close to 512 MB. The limit counts the whole request, so a file within about 1 KB of it is refused.
- `GetBackupArtifact` in the controller catches another exception than the service throws. Asking for a backup that is gone then
  probably gives a server error instead of "not found". Found by reading.
- A new backup whose very first byte is damaged gets the old, vaguer message, which does not say that nothing was changed.
- "Restore operation is Failed" reads clumsily, and the messages do not say what to do next; only the documentation does.
- `RestoreBackup` in `DatabaseManagementService` is one long method.
- The question closes without fading out.
