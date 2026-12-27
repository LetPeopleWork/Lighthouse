# Story 6758: backups use a random salt and are verified before restore

ADO Story 6758. The request is in `handoff.json`; where it came from is left out there.

## DISCUSS (2026-12-26)

### Who and why

An administrator who keeps backups outside Lighthouse can trust that a restore brings back what was backed up. Today a changed
file is only noticed if decrypting or unpacking it happens to fail. All backups also share one fixed salt, so work spent on
guessing passwords for one backup counts for every other.

### Maintainer decisions

| # | Decision | Status |
|---|---|---|
| M1 | DISCOVER and DIVERGE are skipped. DISCUSS, DESIGN and DEVOPS run now; DELIVER starts later. | Confirmed |
| M2 | Quantum-safe encryption where needed and possible. A backup uses a password and a symmetric key, no public key, so 256-bit keys meet this and no post-quantum key exchange applies. | Confirmed |
| M3 | An older Lighthouse version need not open new backups. New versions must still open old ones. | Confirmed |
| M4 | Restoring an old backup warns first that it cannot be verified, and needs an explicit "Restore anyway". | Confirmed |
| M5 | For new backups, a wrong password and a changed file get two separate messages. | Confirmed |
| M6 | No rule for backup passwords. The cost of each guess is raised instead, and the docs advise a long password. | Confirmed |
| M7 | A header this version does not accept gets a third message: "This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed." | Confirmed |
| M8 | While a confirmed restore runs, Cancel, Escape and a click outside the dialog do nothing. | Confirmed |

### What the user sees (proposed; reviewed at the start of DELIVER)

Settings, System, Database. The page keeps its layout. The dialog reuses the one for unreadable credentials.

```
 ── restoring a backup from before this change ────────────────────────
 ┌ This backup cannot be verified ───────────────────────────────────┐
 │ It was made by an older version of Lighthouse, which did not      │
 │ protect backups against changes. Nothing has been changed yet.    │
 │                                                                   │
 │ Restore it only if you trust where the file comes from.           │
 │                                   [Cancel]  [Restore anyway]      │
 └───────────────────────────────────────────────────────────────────┘

 ── failures, in the existing error alert ─────────────────────────────
 ⊗ The password is wrong. Nothing has been changed.
 ⊗ This backup was changed or is damaged. Nothing has been changed.
```

- Loading: the Restore button and "Restore anyway" keep today's loading state while the file is checked and restored.
- Failure: every other failure keeps today's error alert.

### Slices

| Slice | What it delivers | Depends on |
|---|---|---|
| S1 | New backups have their own salt and are verified before a restore; wrong password and changed file are told apart | none |
| S2 | An old backup warns first and is restored after "Restore anyway" | S1 |

S1 is the walking skeleton: from Create Backup to a restored database. Until S2 is in, an old backup restores as it does today,
so S1 breaks nothing by itself. Release both together.

### Cases looked at

No model was run: one file goes through one restore at a time, and the cases are few enough to list.

| File | Password | Answer |
|---|---|---|
| New, unchanged | right | restored |
| New, unchanged | wrong | wrong password |
| New, content changed, cut off, reordered or extended | right | changed or damaged |
| New, header damaged after the marker | right | changed or damaged |
| New, header edited on purpose with its checksum recomputed | right | refused; reads as a wrong password, because the two cannot be told apart |
| New, start of the header removed or changed so that it looks old | any | refused with today's message for old files; "Restore anyway" is not offered |
| Old | right | warning, then restored after "Restore anyway" |
| Old | wrong | today's shared message, no warning |
| Old, its credentials unreadable here | right | first this warning, then the existing question about credentials |
| Encrypted the old way, but not a zip inside | right | today's message that it is not a valid backup, no warning |
| Not a backup | any | today's shared message |

An old backup is only recognised as one after it was decrypted and unpacked. That way the warning never appears for a file that is
not a backup, and a new backup without its header cannot get past verification as an old one.

### Questions for DESIGN

- AES-GCM in blocks, or AES-CBC with HMAC: restore accepts uploads up to 512 MB, which should not be held in memory.
- What the header holds, and how a later change of the format or the cost is recognised.
- Which key derivation and how much of it, and how a header with an absurd cost is kept from blocking the server.
- How both confirmations (old backup, unreadable credentials) travel in one restore request.

### Suggestion, not in scope

`GetBackupArtifact` in the controller catches `KeyNotFoundException`, but the service throws `FileNotFoundException`. An unknown
backup ID therefore does not get the intended "not found". Found by reading; not tested.

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | None. The same page and endpoints, for System Administrators as today. |
| Lighthouse-Clients CLI / MCP | No change. Neither client calls the backup or restore endpoints (searched on 2026-12-26). The restore request gains an optional field and the answer new failure codes, so `openapi/v1.json` changes. |
| Website marketing surface | N/A, it is a security improvement; the release notes are its place. |
| Context map | No context: the platform lane, area `DatabaseManagement`. No new glossary term, domain event or edge. UI surface: System, Database, where it already is. |
| Improvement backlog | N/A, asked only for new Epics. |

## DESIGN (2026-12-26)

The records are in `handoff.json`, readable as `architecture.md`. The file format is in
`docs/product/architecture/ADR-019.md`, accepted by the maintainer on 2026-12-26. Nothing is built.

### Answers to the questions of DISCUSS

| Question | Answer |
|---|---|
| Cipher | AES-256-GCM in segments of 64 KB (the STREAM construction, laid out as in the `age` file format). Memory stays at one segment, and nothing is unpacked before the last segment was accepted. |
| Header | Marker, format version, key derivation, iterations, salt, and a tag over all of it. The tag tells a wrong password from changed content. A checksum over the header, checked first, makes accidental damage to the header read as damage and not as a wrong password. |
| Key derivation | PBKDF2-HMAC-SHA-256 with 600,000 iterations (OWASP), six times today's. A reader accepts 600,000 to 10,000,000. .NET 11 has no memory-hard function; the header leaves room for one. |
| Two confirmations | A second optional form field `restoreUnverifiableBackup` beside `removeUnreadableCredentials`. The old-backup question comes first, then the one about credentials, then the database. |

New failure codes: `WrongPassword` and `BackupChanged` (S1), `BackupNotVerifiable` (S2).

### API

The restore stays on REST. Story 6988 moves database management to GraphQL later, keeps the file transfers on plain HTTP, and
says that this Story does not wait for it.

### Good to know


- The format adds about 128 KB at 512 MB, so an archive that close to the upload limit can be downloaded but not restored through the
  page. The limit stays as it is.

### Review

The first design review (2026-12-26) rejected the design on four points: an architecture law on catching cryptographic failures (two
findings), the chart test above, and a law that could not catch the defect it names. All were repaired and the header checksum was added.
The second review accepted it the same day. Two small points stay:

- For the acceptance designer in S1: the rows with format version 0 and 2 keep the old checksum. A recomputed one would also pass in a
  reader that checks the checksum before the version.
- Damage to the first 16 bytes, the marker, still gives today's shared message, because the file no longer shows that it is a new one.

### Slow tests in this area

Backend cost from CI run 51947759418, frontend from 51948603564.

| Test | Cost | Plan |
|---|---|---|
| `Story6084HistoryFillAlwaysOnTest` (starts a host) | 22.8 s, 12 rows | S2 moves its 4 restore rows and the clear row (about 18 s) to the service port; it stays on the list for the rest |
| `RestoreAndClearWhileTheDatabaseIsOpenTest` | 8.4 s | Stays, no host |
| `DatabaseManagementServiceTest` | 4.2 s | Stays, no host |
| `RestoreWithoutUnreadableCredentialsTest`, `RestoreStopsWhenNoStoredCredentialCanBeReadTest` | 2.1 s, 1.7 s | Stay, no host |
| `DatabaseManagementCompatibilityTest` | 0.5 s | Replaced in S2: it decrypts with its own copy of the code, so it cannot fail when the product breaks |
| `DatabaseManagementSettings.test.tsx` | 3.4 s, 22 tests | S2 moves the rules to `restoreQuestion.test.ts`; one component test per question stays |

### Not verified

Windows, macOS, and a file of the full 512 MB. The chart job of CI restores on a real Postgres. The real old backup files are
restored by the tests of S2, here and in CI.

## DEVOPS (2026-12-26)

No platform risk that needs work: no new service, package, setting, migration or port, and no change to the chart itself. S2 changes
one chart test: `chart/tests/upgrade-path/backup-restore.sh` restores a backup of the previous release and has to confirm it.

| Subject | Answer |
|---|---|
| Deployment | None beyond the release. No CI workflow changes; the chart test script in S2 starts the chart workflow. |
| Rolling update | While old and new processes run side by side, an old one refuses a new backup with today's message and changes nothing. |
| Going back a version | A backup made by the new version does not open there (M3). Use the backup made before the upgrade, as the installation page already says. |
| Load | One key derivation per backup or restore, about 0.08 s; a prepared header costs at most about 1.4 s. Only System Administrators reach it, one operation at a time. |
| Disk | As today: a restore briefly holds the upload, the zip and the unpacked files in the temp folder. |
| Observability | The existing operation log lines and failure codes. A refused file is logged with its code, never with the password or key. |
| API contract | New values in an answer count as breaking for the contract gate, so the commit of each slice carries the `API-Breaking-Change:` trailer. |
| Usage-data event | N/A, because this protects a file and is not a feature somebody chooses to use. How often a restore is refused would say something about an installation's incidents, which we do not want to collect. |

Next: DELIVER, when the maintainer starts it. It opens with the sketch review and the rigor profile (proposed: `thorough` for both slices).

## DELIVER

### Maintainer decisions at the start (2026-12-27)

| # | Decision |
|---|---|
| V1 | The sketch under "What the user sees" is approved as shown, for S1 and S2: the dialog with its title, text and the buttons Cancel and Restore anyway, the error messages (M7 included), and today's loading state on the pressed button. The dialog cannot be closed while a restore runs (M8). |
| V2 | Rigor `thorough` for S1 and S2: `opus` for the acceptance designer, the crafter and the architect, `sonnet` for reviewers and the examiner. |
| V3 | Each slice ends with a refactor and a review. Mutation testing runs once, at the end, on frozen code. |
| V4 | Each slice is pushed when its gates are green. If `main` moved, it is merged and both stacks are built again before the push. A conflict that is not trivial stops the run. |
| V5 | S1 and S2 are released together (K6 of the design). |

### Slice S1 (built 2026-12-27)

- Accepted by its review in round 2. Round 1 found that a backup whose very last write fails left a half-written file behind.
- The scenarios keep comparing the failure code as text, although D15 lets the last refactor type it. Changing an approved test file
  needs a new approval, and the text comparison proves the same.
- Checked on a running Lighthouse: unchanged backups bring the data back; 19 kinds of change are refused with nothing changed.
- The password of the two old backup files is set on this machine too, so the browser test and the tests on those files can run here.

### Slice S2 and the final refactoring (built 2026-12-27)

- Accepted by its review in round 2. Round 1 found no fault in the product, but a lost check: that a confirmed restore sends the
  chosen file and password again.
- `RestoreBackup_EncryptedFileThatIsNotAZip` is deleted, although the design keeps it: a scenario of S2 proves the same thing, and
  also that the database is unchanged.
- The dialog disappears at once when it closes, without fading out, because it exists only while a question is open.
- `RestoreBackup_WrongPassword_FailsWithoutTouchingTheDatabase` is deleted too. Three scenarios prove it: a new backup changed in
  its first byte, Restore anyway with a wrong password, and a new backup that lost its marker.

### An older fault, fixed here: a backup above 128 MiB could not be restored

Found by the whole-candidate review with an upload of 130 MiB: 400, `Multipart body length limit 134217728 exceeded`. The restore
endpoint raised the limit of the request to 512 MiB, but not the one of the form, since it was written in March 2026. This Story
did not cause it. The maintainer decided on 2026-12-27 to fix it here, without a Bug: both limits are now 512 MiB, and the user
documentation names the limit and the one a reverse proxy adds.

### Another older fault, fixed here: a SQLite backup took the locks from the running server

Found on 2026-12-27 while the examine command was built. Backup copied the live file, its `-wal` and its `-shm` byte by byte, since
March 2026. Linux and macOS drop every lock a process holds on a file when that process closes any handle on it. The next program
that opened the database then took it for unused and removed its log, and the running server's next write failed with "database disk
image is malformed". The three files were also copied one after the other, so a save in between could spoil the backup on any system.

Backup now goes through SQLite's online backup, as restore and clear do since Bug 6654. The maintainer decided to fix it here or leave
it, without a Bug. Seen on Linux only: the loss of the locks in a test, the broken write in a script, and a running Lighthouse that
keeps saving after the fix. A new backup holds one database file; an older one with its `-wal` beside it still restores.
