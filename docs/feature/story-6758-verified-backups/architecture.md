# Architecture brief: story\-6758\-verified\-backups

## Paradigm

object_oriented

## Shared records

### Decisions

#### D1

```text
File format, version 1. All numbers are big-endian. Bytes 0-15: the ASCII text LighthouseBackup. Byte 16: format version, 1. Byte 17: key derivation, 1 = PBKDF2 with HMAC-SHA-256. Bytes 18-21: iterations, unsigned, 600000 for new backups. Bytes 22-53: 32 random salt bytes from RandomNumberGenerator, new for every backup. Bytes 54-85: header tag, HMAC-SHA-256 over bytes 0-53 with the header key. Bytes 86-117: header checksum, plain SHA-256 over bytes 0-85, without a key. From byte 118: the zip archive in segments of 65536 bytes, each encrypted with AES-256-GCM and followed by its 16-byte tag; only the last segment may be shorter, and it is empty only when the archive is empty. Nonce of a segment, 12 bytes: an 11-byte counter from 0, then 1 for the last segment and 0 for every other. No associated data.
```
Governed slices: S1, S2

#### D2

```text
Keys. Password key = PBKDF2-HMAC-SHA-256(UTF-8 password, salt, iterations, 32 bytes): never more than 32 bytes, because longer output costs the server more and a guesser nothing. Header key = HKDF-Expand-SHA-256(password key, ASCII "Lighthouse backup v1 header", 32). Content key = the same with "Lighthouse backup v1 content". All keys are 256 bits, which keeps the quantum-safe decision. Because every file has its own salt, a content key encrypts one file only, so a counter as nonce never repeats under a key.
```
Governed slices: S1, S2

#### D3

```text
Cipher choice: AES-256-GCM in segments after STREAM (Hoang, Reyhanitabar, Rogaway, Vizar, 2015), with the segment size and nonce layout the age file format uses. The counter refuses reordered, repeated and dropped segments; the last-segment mark refuses a file cut at a segment border or extended. Header bytes are not repeated as associated data: the header tag and the checksum already cover them and the keys depend on them, so no change could be caught by that alone. Rejected: AES-CBC with HMAC over the file (sound, but composed by hand, two passes, more to get wrong); one AES-GCM call over the file (needs the whole file in memory twice); the AES-256 zip encryption .NET 11 now has (WinZip AES: its key derivation is fixed at 1000 rounds of PBKDF2 with SHA-1, a hundredth of today's guessing cost, and it does not protect the zip's own directory); the age or libsodium libraries (a new package, native files for every platform, or a key derivation .NET does not have).
```
Governed slices: S1

#### D4

```text
Which change reads as what, for a file that starts with the marker, in the order of the checks. Format version other than 1: changed, damaged or newer version, because the rest of the layout is unknown. File shorter than 118 bytes, or the header checksum does not match: changed or damaged; so accidental damage to the salt, the iterations, the header tag or the checksum itself never reads as a wrong password. Checksum right, but the key derivation or iterations are not accepted: changed, damaged or newer version. Checksum right and the header tag does not match: wrong password. Any change after byte 117 with the right password: changed or damaged. What stays: somebody who edits the header on purpose can compute a fitting checksum, and such a file reads as a wrong password. It is still refused; only the message is the other one, and nobody can tell the two apart without the password. The checksum gives a password guesser nothing: it is computed from bytes that stand openly in the same file. The marker is in it because all bytes before the checksum is the simplest rule; it decides nothing there, since a file with another marker is not read as this format. The header tag does not make a guess cheaper in practice: every guess still pays the full key derivation (1.2 million SHA-256 blocks); the tag only saves it one segment check, and without the tag that segment check would answer the same question.
```
Governed slices: S1

#### D5

```text
Guessing cost: PBKDF2-HMAC-SHA-256 with 600000 iterations, six times today's 100000. Source: OWASP Password Storage Cheat Sheet, value for PBKDF2-HMAC-SHA256. .NET 11.0.1 has no memory-hard key derivation: its System.Security.Cryptography holds no Argon2, scrypt or balloon type, and the request for Argon2 (dotnet/runtime issue 19933) is still open. An Argon2 package is not taken: it would put a third-party implementation in the way of every restore for years. Byte 17 leaves room for one later without a new file layout. Accepted iterations on reading: 600000 to 10000000 inclusive. The lower bound keeps a prepared file from lowering the cost, the upper bound keeps it from holding the server.
```
Governed slices: S1

#### D6

```text
Reading order, so that nothing unverified is unpacked and no key is derived for a damaged header: marker, version, length and checksum, accepted values, derive the key, check the header tag in fixed time, then decrypt and check segment by segment into a private working file. An empty last segment after a full one is refused as changed: the writer never makes one, and one content must have one form. Only when the last segment has been accepted may the zip be unpacked. If any segment fails, the working file is deleted and the restore stops. Memory stays at one segment, whatever the file size. The database provider is called only after this and after the existing credential check.
```
Governed slices: S1

#### D7

```text
New or old is decided by the marker alone. A file that starts with the marker is read only as a new backup and never by the old reader, whatever the request confirms. Any other file goes to the old reader. An old backup starts with 16 random bytes, so taking one for a new backup has a chance of 1 in 2 to the power of 128. A new backup whose marker was changed or removed goes to the old reader and fails there, because the old key is another key: decryption gives noise, and noise is not a zip archive with a directory. It then gets the message old files get today, and no question.
```
Governed slices: S1, S2

#### D8

```text
Owners, all in Lighthouse.Backend.Platform.DatabaseManagement, one type per file. SealedBackupFile: the one entry for the service; Write(Stream content, sealedPath, password), IsOne(path), Open(sealedPath, archivePath, password) returning BackupOpening. BackupHeader: value object for bytes 0-117; creates a header with a new salt and later closes it with tag and checksum, and reads one, answering either a header or the refusal Changed or UnknownFormat. Reading takes no password, so it cannot derive a key; BackupKeys takes a BackupHeader, so no key is derived from a header that was refused. BackupKeys: derives the two keys and answers whether a header tag matches. SealedSegments: encrypts and decrypts the segments between two streams with a given key, and knows nothing about passwords, so its tests do not pay the key derivation. OldBackupFile: reads the old format only; nothing writes it any more. BackupOpening: closed enum Opened, WrongPassword, Changed, UnknownFormat. DatabaseManagementService keeps the order of steps, zip and unzip, and turns a BackupOpening into a failure code and text. No interface and no registration in Program.cs: there is one implementation and no test needs to replace it. Catching: SealedSegments catches only AuthenticationTagMismatchException, .NET's one answer to a failed segment tag, as SecretEnvelope does; the other new types catch no cryptographic failure. OldBackupFile holds the one catch of CryptographicException, which moves with the old reader.
```
Governed slices: S1

#### D9

```text
Working files. Each operation works in one folder made with Directory.CreateTempSubdirectory, which on Linux and macOS only the account of the server can read. Everything in plain form lives inside it: the provider's files, the zip before encryption, the zip after decryption, the unpacked files. The folder is deleted in a finally block on every path, and a deletion that fails is logged as a warning instead of being ignored. This closes a gap of today, where a failed encryption leaves the plain zip in the temp folder. A half-written encrypted file is deleted when writing it fails. The finished encrypted file stays in the temp folder for the download, as today. A server process that is killed can still leave a working folder behind, as today.
```
Governed slices: S1

#### D10

```text
Codes and texts. DatabaseOperationFailure gains WrongPassword and BackupChanged (S1) and BackupNotVerifiable (S2). Texts: "The password is wrong. Nothing has been changed."; "This backup was changed or is damaged. Nothing has been changed."; for an unknown format, with code BackupChanged: "This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed."; for BackupNotVerifiable: "It was made by an older version of Lighthouse, which did not protect backups against changes. Nothing has been changed yet." Failures of old files keep today's texts and no code. The page shows the text and decides only on the code.
```
Governed slices: S1, S2

#### D11

```text
Two confirmations in one stateless request. IDatabaseManagementService.RestoreBackup gains a last optional parameter UnverifiableBackup onUnverifiable = StopRestore, a closed enum StopRestore, Restore, beside the existing UnreadableCredentials. The form gains the optional field restoreUnverifiableBackup, absent means false. Each request carries every confirmation given so far, so an old backup with unreadable credentials takes up to three requests: none, the first, both. The service asks about the unverifiable backup first, after decrypting and unpacking and before staging, then about the credentials. Rejected: one field with a list of confirmations (harder to describe in the API document, no gain for two); keeping the upload on the server between requests (a decryptable database waits on disk and needs an expiry); one confirmation for both questions (it would remove credentials nobody was asked about).
```
Governed slices: S2

#### D12

```text
Screens (System, Database tab, already the target surface). The two dialogs become one component, RestoreQuestionDialog, with title, text, confirm label, loading and two callbacks. The page holds one question or none, so two dialogs can never be open together. The rules sit in restoreQuestion.ts without a DOM: which question a status asks, and which confirmations the next request carries once a question is answered. Pressing Restore Backup starts with no confirmation; Cancel keeps the file and password and drops the confirmations. Dialog title "This backup cannot be verified", the reason text, "Restore it only if you trust where the file comes from.", buttons Cancel and Restore anyway. The page fetches no new data. Loading look: Restore Backup, or the confirm button of the open dialog, shows its loading state, as today. Failure look: the existing error alert, with the dialog closed. Correction to the sketch, for its review: while a confirmed restore runs, Cancel, Escape and a click outside do nothing, because closing would look like stopping a restore that goes on.
```
Governed slices: S2

#### D13

```text
The download keeps the name Lighthouse_Backup_<date>.zip and the type application/zip, although no version of the file is a real zip. The file picker accepts only .zip, the documentation and people's own scripts use that name, and older backups carry it. The format is recognised by its marker, never by its name.
```
Governed slices: S1

#### D14

```text
No formal model. No model for the restore: requests share no state with each other, the existing maintenance gate admits one database operation at a time, and the stop, copy and credential-removal order is already modelled for ADR-286 and is not changed; the new stop comes before all of it. No model for the file format: it is a pure function of file and password with a finite set of answers. Its laws were run against a throwaway encoder and decoder outside the repository, and become native tests in S1. No liveness claim: one bounded request that waits on nobody.
```
Governed slices: S1, S2

#### D15

```text
Tests. TestHelpers/ReferenceBackupFile.cs writes and reads version 1 from the ADR's table without calling product code, and keeps the bytes it made per password, so a test class pays the key derivation for it once. It can also write what the product never does: a header value with a fitting checksum, and an empty last segment after a full one. EncryptedBackupStream stays as it is in S1, where old files still restore without a question. In S2 it becomes OldBackupFileWriter and serves only tests about old backups; it takes any bytes as content, so a test can encrypt something that is no zip. Tests that merely need some backup take ReferenceBackupFile. A database whose segments a test exchanges holds a table with 262144 bytes from a seeded Random: they do not compress, so the backup has at least four full segments. How sealing fails in a test: SealedBackupFile.Write takes its content as a Stream, so its test hands it one that throws after the first segment and finds no sealed file afterwards; the service test lets the provider mock write its file and then throw, and finds the folder the mock was given gone. The oracles are written before the product code exists and C# does not compile unknown names, so at RED they read a failure code as text and reach a new parameter by reflection, as the tests of ADR-286 did; the slice's last refactor makes them typed. The repository has no backend property library and none is added: generated cases come from a seeded Random whose seed and case are printed on failure.
```
Governed slices: S1, S2

#### D16

```text
Slow tests of this subject and their plan. Story6084HistoryFillAlwaysOnTest starts a host per scenario, 22.8 s for 12 rows in the CI run of 2026-12-26; its four restore rows and its clear row, about 18 s, move to the service port in S2, which touches them anyway; the class stays on the list of host users for its other rows. DatabaseManagementCompatibilityTest, 0.5 s, decrypts the 2026-03-24 files with its own copy of the old code and so cannot fail when the product breaks; S2 replaces it with a test that restores those files through the service. RestoreAndClearWhileTheDatabaseIsOpenTest, 8.4 s of which 7.3 s is the first-test start-up, RestoreWithoutUnreadableCredentialsTest, 2.1 s, RestoreStopsWhenNoStoredCredentialCanBeReadTest, 1.7 s, and DatabaseManagementServiceTest, 4.2 s, already run without a host and stay. DatabaseManagementSettings.test.tsx, 3.4 s for 22 tests: in S2 the rows about which answer opens which dialog, and what a retry sends, move to restoreQuestion.test.ts; one component test per question stays.
```
Governed slices: S1, S2

#### D17

```text
Documentation. S1: docs/settings/databasemanagement.md (new format, 600000 iterations, a check before restore, the two messages, a long password because the password is the only protection of a file somebody else holds, new backups do not open in older versions), docs/security.md (its table states today's cipher and 100000 iterations), docs/compliance/cra-self-assessment.md row 1.5, ARCHITECTURE.md (row for the ADR). S2: docs/settings/databasemanagement.md (the question about old backups; make a new backup after upgrading). No change: docs/dataprotection.md says only that a download is encrypted under the chosen password; docs/Installation/installation.md and kubernetes.md describe going back with a backup taken before the upgrade, which the older version made itself and can read.
```
Governed slices: S1, S2

#### D18

```text
File layout and prefactoring per touched file. DatabaseManagementService.cs: one type; S1 first moves the old reader out of it. DatabaseManagementSettings.tsx: one component; S2 first moves the credentials dialog out of it. DatabaseManagementTypes.ts and the frontend DatabaseManagementService.ts hold two types each and stay together, as every API service and wire-type file of the frontend does. DatabaseManagementController.cs keeps its nested request record. SecretReadPathSourceStructureTest.cs and PlatformLaneMembership.cs change by one line each and keep their layout. backup-restore.sh is one script; nothing moves. Every new file holds one type.
```
Governed slices: S1, S2

#### D19

```text
The exemption moves with the code it describes. SecretReadPathSourceStructureTest lets two named files outside Platform/Encryption catch CryptographicException, and fails when a named file no longer has such a catch. One of them is DatabaseManagementService.cs, whose only such catch belongs to the old reader. In the commit that moves the old reader, the constant BackupArchiveReader names Platform/DatabaseManagement/OldBackupFile.cs instead; its comment stays true. The number of exemptions stays two, and this one now covers a small type that does nothing but read old files instead of the whole service. PlatformLaneMembership.StringsTheMoveRenames lists the old constant as a string an earlier move rewrote; that text is gone from the file, so its row is taken off, as the message of that check says. The rule that the move's strings name only new places keeps its other row. Rejected: keeping the catch in the service, away from the only code that can cause it, which would leave the whole service exempt; a check of the padding by hand, which needs no exemption but is cryptography of our own.
```
Governed slices: S1

#### D20

```text
The chart's upgrade check restores a real old backup. chart/tests/upgrade-path/backup-restore.sh takes a backup on the chart version BEFORE_CHART names, now 0.1.26, and restores it on the chart of the repository with file and password only. It sends restoreUnverifiableBackup=true when the file does not start with the text LighthouseBackup, and nothing otherwise. So the decision follows the file and not a version number: nobody has to remember to take the confirmation out once BEFORE_CHART names a version that writes the new format, and the scenario with a fresh backup proves that a new file needs no confirmation. The chart installs a released image, not this source, so the scenario first meets the question when the chart's appVersion names a release with this Story; until then the server ignores the field. Searched for other callers of the restore endpoint in the whole repository, including scripts, workflows, the chart, the browser tests and the Standalone app: none.
```
Governed slices: S2

### Constraints

#### K1

```text
Input bounds kept: an upload of at most 512 MiB and a password that is not empty. No other rule for passwords, by the maintainer's decision.
```
Governed slices: S1, S2

#### K2

```text
Memory during backup and restore does not grow with the file: one 65536-byte segment and its tag.
```
Governed slices: S1

#### K3

```text
Iterations accepted in a header: 600000 to 10000000, both included, read as an unsigned number. Format version 1 and key derivation 1 are the only accepted values. A header is 118 bytes.
```
Governed slices: S1

#### K4

```text
No new package, no schema change, no migration, no setting.
```
Governed slices: S1, S2

#### K5

```text
A stopped or refused restore writes nothing to the database: the provider's RestoreBackup is not called.
```
Governed slices: S1, S2

#### K6

```text
Between S1 and S2 an old backup restores as today, without a question. Release both slices together.
```
Governed slices: S1, S2

#### K7

```text
Not promised: a new backup that is replaced by another valid new backup made with the same password is not noticed, and neither is a file somebody built who knows the password.
```
Governed slices: S1

#### K8

```text
Every backend test filter ends with the five live-connector exclusions. No new test starts a host or a container.
```
Governed slices: S1, S2

#### K9

```text
An old backup cannot be verified; restoring one warns first and needs an explicit restore anyway
```

#### K10

```text
For new backups a wrong password and a changed file get two separate messages
```

#### K11

```text
No rule for backup passwords; the key derivation cost is raised instead and the documentation advises a long password
```

#### K12

```text
Quantum-safe encryption where needed and possible: 256-bit symmetric keys. No public-key encryption is involved, so no post-quantum key exchange applies
```

#### K13

```text
Older Lighthouse versions need not open new backups; new versions must open old ones
```

### Reuse

None.

### Impact

None.

### Agreement

Backup file format version 1\, as the ADR states it

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedBackupFile\.cs

Producer

Migrated

```text
Writes only version 1.
```

Backup file format version 1\, as the ADR states it

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseManagementService\.cs\:95

Consumer

Migrated

```text
Reads version 1 and, through OldBackupFile, every backup made before it.
```

POST database\-management\/restore\: form fields file\, password\, removeUnreadableCredentials\, restoreUnverifiableBackup\; answer DatabaseOperationStatus with failureCode

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DatabaseManagementController\.cs\:59

Producer

Migrated

```text
Gains one optional field; the answer gains three code values.
```

POST database\-management\/restore\: form fields file\, password\, removeUnreadableCredentials\, restoreUnverifiableBackup\; answer DatabaseOperationStatus with failureCode

Lighthouse\.Frontend\/src\/services\/Api\/DatabaseManagementService\.ts\:55

Consumer

Migrated

```text
Sends each confirmation only when it was given; one choices object replaces the boolean parameter.
```

POST database\-management\/restore\: form fields file\, password\, removeUnreadableCredentials\, restoreUnverifiableBackup\; answer DatabaseOperationStatus with failureCode

Lighthouse\.Frontend\/src\/models\/DatabaseManagement\/DatabaseManagementTypes\.ts\:13

Consumer

Migrated

```text
The failureCode union gains the new values in the slice that sends them.
```

POST database\-management\/restore\: form fields file\, password\, removeUnreadableCredentials\, restoreUnverifiableBackup\; answer DatabaseOperationStatus with failureCode

Lighthouse\.EndToEndTests\/tests\/models\/settings\/DatabaseManagement\/DatabaseManagementPage\.ts\:48

Consumer

Migrated

```text
In S2 restoring the old fixture answers the question with Restore anyway; restoring the new backup expects no question.
```

POST database\-management\/restore\: form fields file\, password\, removeUnreadableCredentials\, restoreUnverifiableBackup\; answer DatabaseOperationStatus with failureCode

chart\/tests\/upgrade\-path\/backup\-restore\.sh

Consumer

Migrated

```text
Sends restoreUnverifiableBackup=true for a file without the marker of the new format, nothing for one that has it.
```

Backup file format version 1\, as the ADR states it

chart\/tests\/upgrade\-path\/backup\-restore\.sh

Consumer

Migrated

```text
Compares the first 16 bytes with the marker and reads nothing else.
```

### Not applicable

None.

### Boundaries

```text
IDatabaseManagementService: CreateBackup, GetBackupArtifact, RestoreBackup; driven by DatabaseManagementController and by the acceptance scenarios
```

#### Driven ports

```text
IDatabaseManagementProvider (SQLite, Postgres), unchanged
```

```text
IEncryptionKeyRingHolder with the credential readability probe, unchanged
```

```text
DatabaseManagementController to IDatabaseManagementService; DatabaseManagementService to SealedBackupFile, OldBackupFile and IDatabaseManagementProvider; SealedBackupFile to BackupHeader, BackupKeys and SealedSegments. The format types depend only on .NET cryptography and streams, not on the service, the provider or the key ring.
```

#### Failures

None.

### Observations

```text
The DatabaseOperationStatus that RestoreBackup answers: State, FailureCode, FailureReason
```

DatabaseOperationStatus

```text
A wrong password from a header that somebody edited on purpose and gave a fitting checksum.
```

```text
Whether and with which files the provider's RestoreBackup was called, and the live database rows read before and after
```

recorded calls and table rows

```text
Whether a refused restore had already decrypted some segments into its private folder.
```

```text
The bytes of the downloaded file, read by ReferenceBackupFile
```

bytes

```text
How good the random source is; only that two files differ in their salt.
```

### Equality

backup and restored content

```text
Same relative file names with the same bytes. Two sealed files of the same content are never equal byte for byte, because the salt differs.
```

### Constructors

None.

### Laws

None.

### Refuted

None.

### Claims

None.

### States

None.

### Models

None.

### Closure

None.

### Risks

None.

### Architectural tests

#### T1

```text
Every type of the platform lane is on the membership map with its area. The new types get their rows in the commit that creates them; no new law.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembershipArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~PlatformLaneMembershipArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### T2

```text
The platform lane keeps its dependency directions: the format types depend on no context, provider or key ring.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~PlatformLaneBoundariesArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### T5

```text
Only named files outside the encryption code catch a cryptographic failure, and each named file really does. The backup exemption names OldBackupFile.cs; no other new type needs one.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SecretReadPathSourceStructureTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~SecretReadPathSourceStructureTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### T6

```text
The strings of rules and lists name a moved type only in its new place; it reads the list the exemption's row leaves.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformDatabaseAndSeedingLayoutArchUnitTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~PlatformDatabaseAndSeedingLayoutArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

### Contract tests

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/BackupHeader\.cs

Create

```text
Bytes 0 to 117, the checksum and the accepted values.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/BackupKeys\.cs

Create

```text
The two keys and the header tag check.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedSegments\.cs

Create

```text
Encryption and decryption of the segments.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedBackupFile\.cs

Create

```text
The one entry to the new format; writes from a stream and deletes a half-written file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/BackupOpening\.cs

Create

```text
The four answers of opening a file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/OldBackupFile\.cs

Create

```text
The old reader with its one catch, moved unchanged out of the service.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseManagementService\.cs

Extend

```text
Writes and opens through SealedBackupFile, maps answers to codes and texts, keeps plain files in one private folder.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseOperationFailure\.cs

Extend

```text
WrongPassword, BackupChanged.
```

Lighthouse\.Frontend\/src\/models\/DatabaseManagement\/DatabaseManagementTypes\.ts

Extend

```text
The two new codes; the page already shows the text of any failure.
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
A row per new type. Changes with the production types: a row for a type that does not exist yet fails the map. In the prefactoring commit the row for the old exemption text leaves StringsTheMoveRenames.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/SealedSegmentsTest\.cs

Create

```text
Segment laws with a given key, without paying the key derivation, including an empty last segment after a full one. Written with the type, which the oracle cannot name before it exists.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/SealedBackupFileTest\.cs

Create

```text
One row per answer of Open; content that fails while it is read leaves no sealed file.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/DatabaseManagementServiceTest\.cs

Extend

```text
A provider that writes its file and then fails leaves no working folder; the working-files row names the new places.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupFormatVersionOneStaysReadableTest\.cs

Create

```text
The kept version 1 file; its bytes come from the finished product.
```

docs\/settings\/databasemanagement\.md

Extend

```text
New format, check before restore, messages, password advice, older versions.
```

docs\/security\.md

Extend

```text
The table row about database backups.
```

docs\/compliance\/cra\-self\-assessment\.md

Extend

```text
Row 1.5 says how backups are encrypted and checked.
```

ARCHITECTURE\.md

Extend

```text
ADR row.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/BackupHeaderTest\.cs

Create

```text
Every damaged byte and every boundary of the accepted values, without a key derivation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SecretReadPathSourceStructureTest\.cs

Extend

```text
The backup exemption names OldBackupFile.cs. In the prefactoring commit.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~BackupsAreVerifiedBeforeARestoreTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~Platform.DatabaseManagement|FullyQualifiedName~Acceptance.DatabaseManagement)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~OpenApiCommittedDocumentTest|FullyQualifiedName~PlatformLane|FullyQualifiedName~SecretReadPathSourceStructureTest|FullyQualifiedName~PlatformDatabaseAndSeedingLayoutArchUnitTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/ReferenceBackupFile\.cs

None.

None.

#### Public oracle

```text
Through IDatabaseManagementService over a real SQLite file that also holds 262144 bytes of seeded random data, so that a backup has at least four full segments: create two backups with one password, add a row, and restore one of them, once unchanged, once with a wrong password, and once each with a changed content byte, a cut end, two exchanged segments, an added end and a changed salt byte.
```

```text
Unchanged: Completed, and the rows are those of the backup. The two files hold different salts and ReferenceBackupFile reads both. Wrong password: Failed, WrongPassword, "The password is wrong. Nothing has been changed." Each changed file, the changed salt included: Failed, BackupChanged, "This backup was changed or is damaged. Nothing has been changed." After every refusal the rows are as before.
```

```text
Today's code gives both files the same key, answers a wrong password and a changed file with one shared text and no code, and restores some changed files. A reader that unpacks before the last segment, or checks after the restore, changes the rows. A reader without the header checksum calls the changed salt a wrong password.
```

##### Promises

P1

P2

P3

P4

P5

#### Prefactoring

```text
L3: move the reading of an old backup (fixed-salt key, decryption, its catch and texts) from DatabaseManagementService.cs into the new file OldBackupFile.cs, in its own commit. It makes room for a second format beside it. The same commit adds the row of OldBackupFile to PlatformLaneMembership.cs, points the exemption in SecretReadPathSourceStructureTest.cs at OldBackupFile.cs, and takes the row about the old exemption text off StringsTheMoveRenames. The old writer stays in the service until the behaviour change removes it.
```

```text
Every old backup restores, and every bad file is refused with the same text. The number of files allowed to catch a cryptographic failure stays the same.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/DatabaseManagementServiceTest\.cs

##### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~Platform.DatabaseManagement.DatabaseManagementServiceTest|FullyQualifiedName~SecretReadPathSourceStructureTest|FullyQualifiedName~PlatformDatabaseAndSeedingLayoutArchUnitTest|FullyQualifiedName~PlatformLane)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

DatabaseManagementService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseManagementService\.cs\:95

Extend

```text
Already runs unpack, credential check, provider restore and migration behind the gate; the opened file slots in before unpack.
```

SecretEnvelope

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/Encryption\/SecretEnvelope\.cs\:61

Reuse

```text
Consulted as the house example of AES-GCM with a 16-byte tag; left unchanged, because it seals one short text under a key-ring key and cannot stream a file under a password.
```

DatabaseOperationFailure

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseOperationFailure\.cs\:3

Extend

```text
The one closed failure code; gains two members here and one in S2.
```

OldBackupFile

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/OldBackupFile\.cs

CreateNew

```text
The old reader is private statics inside the service; as its own type it can be kept, untouched, for as long as old backups exist.
```

SealedBackupFile

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedBackupFile\.cs

CreateNew

```text
No type owns a backup file; the format would otherwise be more private statics in the service.
```

BackupHeader

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/BackupHeader\.cs

CreateNew

```text
Owns the accepted versions and costs and the checksum over them; nothing holds them today.
```

BackupKeys

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/BackupKeys\.cs

CreateNew

```text
The key ring derives nothing from a password; ApiKey hashes to a stored text for comparison, which answers another question.
```

SealedSegments

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedSegments\.cs

CreateNew

```text
.NET's AesGcm works on one buffer only; no streaming use of it exists in the code.
```

BackupOpening

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/BackupOpening\.cs

CreateNew

```text
Four expected answers returned as a value instead of exceptions told apart by text.
```

##### Impact

API document

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
Two more values in DatabaseOperationFailure; regenerated with the command OpenApiDocumentWriter names. The contract check of CI treats a new value in an answer as breaking (rule response-property-enum-value-added, level ERR in the current oasdiff source), and GET database-management/status and operations/{operationId} answer with this enum. The commit therefore carries the trailer API-Breaking-Change: a restore can fail for new reasons; no known client reads the code. Not run here, the tool is not installed.
```

host test

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnSpecifications\.cs\:166

UnchangedCompatible

```text
Restores an old-format stream, which still restores without a question in S1.
```

development script

Lighthouse\.Backend\/Restore\-DbBackup\.ps1

UnchangedCompatible

```text
Copies plain database files and never opens a backup made by the application.
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
IDatabaseManagementService: CreateBackup, GetBackupArtifact, RestoreBackup
```

###### Driven ports

```text
IDatabaseManagementProvider, unchanged
```

```text
DatabaseManagementService to SealedBackupFile and OldBackupFile; SealedBackupFile to BackupHeader, BackupKeys and SealedSegments; none of them back.
```

###### Failures

####### B1

```text
The header is intact and its tag does not match the password
```

Refusal

```text
Failed, WrongPassword, provider never asked to restore
```

####### B2

```text
The header checksum does not match, a segment is refused, or the file ends too early
```

Refusal

```text
Failed, BackupChanged, provider never asked to restore, no plain file left; no key was derived when the header was the cause
```

####### B3

```text
The file names another version, or an intact header a key derivation or cost that is not accepted
```

Refusal

```text
Failed, BackupChanged with the text that also names a newer version, at once, without a key derivation
```

####### B4

```text
Writing the plain or the encrypted file fails, for example because the disk is full
```

Refusal

```text
Failed with the system's message as today, database unchanged, no plain file left
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L1

```text
Whatever is sealed opens to the same bytes, and the product and the reference encoder read each other's files.
```

RoundTrip

Infrastructure

SealedBackupFile

###### Treatment

Broad

###### Generator

```text
Any byte content; the segments are tested with a given key, a few whole files with a password
```

0 to 3 segments of 65536 bytes plus a remainder

A fixed list of seeds\; seed and case are printed when a case fails

###### Must include

```text
content of 0 and 1 bytes
```

```text
one byte under, exactly and one byte over a segment
```

```text
exactly two and exactly three segments
```

one alteration per case

```text
None in the library sense: cases run from the smallest content upwards, so the first failure is the smallest one
```

```text
ReferenceBackupFile, written from the ADR's table without product code
```

```text
A reader or writer that disagrees with the table in one offset, byte order, label or nonce fails against the reference although it agrees with itself.
```

###### Evidence

None.

###### L2

```text
With the right key, any change after the header is refused: a flipped bit, a cut, an addition, an exchange, a repetition or a removal of segments, and a segment from another file.
```

Invariant

Infrastructure

SealedSegments

###### Treatment

Broad

###### Generator

```text
A sealed content and one alteration of the listed kinds at a generated place
```

0 to 3 segments of 65536 bytes plus a remainder

A fixed list of seeds\; seed and case are printed when a case fails

###### Must include

```text
content of 0 and 1 bytes
```

```text
one byte under, exactly and one byte over a segment
```

```text
exactly two and exactly three segments
```

```text
a cut exactly at each segment border
```

```text
the last segment removed
```

```text
two full segments exchanged
```

```text
an empty last segment after a full one, sealed with the right key by ReferenceBackupFile
```

one alteration per case

```text
None in the library sense: cases run from the smallest content upwards, so the first failure is the smallest one
```

```text
The answer of SealedSegments and, for one case of each kind, the BackupChanged code of the service
```

```text
Leaving the last-segment mark out of the nonce lets a file cut at a segment border pass; a constant counter lets exchanged segments pass; a reader that takes any last segment accepts the empty one.
```

###### Evidence

None.

###### L3

```text
Each place of the header answers with its own refusal, damage never answers as a wrong password, and no key is derived for a header that is refused.
```

Invariant

Infrastructure

BackupHeader

###### Treatment

Finite

###### Cases

```text
any one of bytes 17 to 117 changed, each byte in turn, checksum left as it was: BackupChanged
```

```text
version 0 and 2: BackupChanged, naming a newer version
```

```text
key derivation 0 and 2 with a fitting checksum: the same
```

```text
iterations 599999, 10000001 and 4294967295 with a fitting checksum: the same
```

```text
iterations 600000 and 10000000 with a fitting checksum: accepted by BackupHeader
```

```text
iterations 600001, one salt byte or one header tag byte changed, each with a fitting checksum: WrongPassword
```

```text
file of 16 and of 117 bytes: BackupChanged
```

```text
A closed list of fields and boundaries. All but the wrong-password cases run on BackupHeader, whose reading takes no password and so cannot derive a key.
```

###### Evidence

None.

##### Refuted

```text
Every changed byte of a new backup is reported as a changed file.
```

```text
The checksum has no key, so whoever edits the header on purpose can compute a fitting one; the key then differs exactly as it does for a wrong password. A key-less check cannot stop that, and a keyed one needs the password. A changed marker makes the file no file of this format.
```

```text
One salt byte changed and the checksum computed again reads as a wrong password. One flipped bit in the marker gets the old shared text, and one in byte 16 the text that also names a newer version. All three are refused.
```

##### Claims

###### C1

```text
A zip is unpacked only after its last segment was accepted.
```

```text
Changed data reaches the unpacker or the database before the change is noticed.
```

SealedBackupFile

```text
Any uploaded file and password
```

SealedBackupFile\.Open returning BackupOpening\.Opened

DatabaseManagementService\.RestoreBackup

```text
A file whose last segment only was changed is refused and the provider's RestoreBackup is not called
```

```text
The compiler does not force the service to look at the answer. SealedBackupFile therefore deletes the decrypted zip on every answer but Opened, so code that ignores the answer finds no file to unpack.
```

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y1

Stressor

```text
Assumption negated: the header can be trusted before the password is checked
```

```text
The server answers and the database is unchanged
```

```text
A key derivation of at most 10000000 iterations, measured at 1.4 s on the design machine
```

```text
A header that keeps the server busy without limit or lowers the cost for new files
```

```text
An administrator can still upload such files one after another; the endpoint is for System Administrators only
```

BackupHeader

###### Y2

Stressor

```text
Assumption negated: the process survives the operation
```

```text
The database is unchanged until the provider's restore starts
```

```text
A working folder with plain data stays on disk, readable only by the server's account on Linux and macOS
```

```text
Plain data readable by other accounts there
```

```text
Left-over folder after a kill; on Windows the protection is that of the temp folder. Same as today, not cleaned up by this story
```

maintainer

###### Y3

SinglePointOfFailure

```text
The password is the only protection of a downloaded file
```

```text
Each guess costs a full key derivation for one file only
```

```text
A short password is still guessed
```

```text
A guess that counts for two backups
```

```text
Password strength is the administrator's choice; the documentation advises a long one
```

maintainer

##### Architectural tests

None.

##### Contract tests

###### T3

```text
Files of format version 1 outlive the version that wrote them. One small version 1 file, with its password, is kept as text in the test, written once by the finished product, and must open in every later version.
```

Backup file format version 1\, as the ADR states it

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedBackupFile\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/SealedBackupFile\.cs

```text
RestoreBackup completes and hands the provider the known content
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupFormatVersionOneStaysReadableTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~BackupFormatVersionOneStaysReadableTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

### S2

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/UnverifiableBackup\.cs

Create

```text
The second confirmation.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/IDatabaseManagementService\.cs

Extend

```text
The new last parameter.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseManagementService\.cs

Extend

```text
Asks after unpacking an old backup and before the credential check.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/DatabaseOperationFailure\.cs

Extend

```text
BackupNotVerifiable.
```

Lighthouse\.Backend\/Lighthouse\.Backend\/API\/DatabaseManagementController\.cs

Extend

```text
Reads restoreUnverifiableBackup.
```

Lighthouse\.Backend\/openapi\/v1\.json

Extend

```text
Regenerated.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembership\.cs

Extend

```text
Row for UnverifiableBackup.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/RestoreQuestionDialog\.tsx

Create

```text
One dialog for both questions.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/restoreQuestion\.ts

Create

```text
Which question an answer asks and what the next request carries.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/restoreQuestion\.test\.ts

Create

```text
The rule without a render.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/DatabaseManagementSettings\.tsx

Extend

```text
Holds one question; sends the confirmations given so far.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/DatabaseManagementSettings\.test\.tsx

Extend

```text
One wiring test per question with its loading and failure look; rule rows leave.
```

Lighthouse\.Frontend\/src\/services\/Api\/DatabaseManagementService\.ts

Extend

```text
Choices object and the new form field.
```

Lighthouse\.Frontend\/src\/services\/Api\/DatabaseManagementService\.test\.ts

Extend

```text
The fields sent for each set of choices.
```

Lighthouse\.Frontend\/src\/models\/DatabaseManagement\/DatabaseManagementTypes\.ts

Extend

```text
BackupNotVerifiable.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/DatabaseManagementControllerTest\.cs

Extend

```text
The form field reaches the service as the closed choice; mocks name the new parameter.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/DatabaseManagementServiceTest\.cs

Extend

```text
Rows that need some backup take a new one; rows that restore an old file confirm. RestoreBackup_EncryptedFileThatIsNotAZip_FailsAsNotAValidBackup stays without a confirmation and also expects no code.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/BehaviourSettings\/Story6084HistoryFillAlwaysOnSpecifications\.cs

Extend

```text
Restore and clear rows leave for the service port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/RestoreAndClearLeaveNoHistoryFillSettingTest\.cs

Create

```text
Those five rows at the service port.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsFromMarch2026StillRestoreTest\.cs

Create

```text
Replaces the test that ran its own copy of the old reader.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/DatabaseManagementCompatibilityTest\.cs

Extend

```text
DELETE this file; the record has no word for a deletion. It decrypts with its own copy of the old code, so it cannot fail when the product breaks. Its two data files stay where they are.
```

Lighthouse\.EndToEndTests\/tests\/models\/settings\/DatabaseManagement\/DatabaseManagementPage\.ts

Extend

```text
Restoring an old backup confirms Restore anyway.
```

Lighthouse\.EndToEndTests\/tests\/specs\/settings\/DatabaseManagement\.spec\.ts

Extend

```text
The fixture restore expects the question; the new backup expects none.
```

docs\/settings\/databasemanagement\.md

Extend

```text
The question about old backups.
```

chart\/tests\/upgrade\-path\/backup\-restore\.sh

Extend

```text
restore_backup sends restoreUnverifiableBackup=true when the file does not start with the marker.
```

chart\/tests\/acceptance\/backup\-restore\-across\-postgres\-major\.feature

Extend

```text
The first scenario says that the restore is confirmed when Lighthouse cannot verify the backup.
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~OldBackupsAskBeforeARestoreTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~Platform.DatabaseManagement|FullyQualifiedName~Acceptance.DatabaseManagement|FullyQualifiedName~DatabaseManagementControllerTest|FullyQualifiedName~Story6084HistoryFill)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~OpenApiCommittedDocumentTest|FullyQualifiedName~PlatformLane|FullyQualifiedName~SecretReadPathSourceStructureTest|FullyQualifiedName~PlatformDatabaseAndSeedingLayoutArchUnitTest|FullyQualifiedName~TestHostUseGuardTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
pnpm --dir Lighthouse.Frontend test src/pages/Settings/DatabaseManagement src/services/Api/DatabaseManagementService.test.ts
bash -n chart/tests/upgrade-path/backup-restore.sh
```

#### Supports

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/OldBackupFileWriter\.cs

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/TestHelpers\/EncryptedBackupStream\.cs

None.

None.

#### Public oracle

```text
Through IDatabaseManagementService over a real SQLite file: restore a file written by OldBackupFileWriter without a confirmation, then with restore anyway; the same with credentials this key cannot read; a new backup without its header, with and without the confirmation; and a text that is no zip, encrypted the old way with the right password, without the confirmation.
```

```text
First: Failed, BackupNotVerifiable, rows unchanged. With restore anyway: Completed, rows of the old backup. With unreadable credentials: BackupNotVerifiable, then CredentialsUnreadable, then Completed once both are given. New backup without its header: Failed with today's text and no code both times, rows unchanged. The text that is no zip: Failed with "Failed to extract the backup archive. The file may be corrupted or not a valid backup." and no code, rows unchanged.
```

```text
S1 restores the old file at once. A question asked by looking at the marker alone also appears for the new backup without its header. A question asked after decrypting and before unpacking appears for the text that is no zip. One flag for both questions removes credentials after the first yes.
```

##### Promises

P6

P7

P8

#### Prefactoring

```text
L3: move the credentials dialog from DatabaseManagementSettings.tsx into the new file RestoreQuestionDialog.tsx, in its own commit. It makes the second question a second use instead of a second copy.
```

```text
Title, text, buttons, loading state, Cancel and Escape of the credentials dialog.
```

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/DatabaseManagementSettings\.test\.tsx

##### Verification

```text
pnpm --dir Lighthouse.Frontend test src/pages/Settings/DatabaseManagement/DatabaseManagementSettings.test.tsx
```

#### Records

##### Decisions

None.

##### Constraints

None.

##### Reuse

IDatabaseManagementService

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/IDatabaseManagementService\.cs\:3

Extend

```text
RestoreBackup gains the second confirmation next to the first.
```

UnverifiableBackup

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/UnverifiableBackup\.cs

CreateNew

```text
UnreadableCredentials answers a different question; one enum for both could not say yes to one and no to the other.
```

RestoreQuestionDialog

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/RestoreQuestionDialog\.tsx

CreateNew

```text
The credentials dialog is inline markup; the second question is the second real use that justifies a component.
```

restoreQuestion

Lighthouse\.Frontend\/src\/pages\/Settings\/DatabaseManagement\/restoreQuestion\.ts

CreateNew

```text
The rule sits in event handlers today, where only a render can test it.
```

##### Impact

command line and MCP clients

docs\/feature\/story\-6758\-verified\-backups\/feature\-delta\.md

UnchangedCompatible

```text
Neither client calls these endpoints, as the DISCUSS checklist records.
```

API document

Lighthouse\.Backend\/openapi\/v1\.json

Changed

```text
One more failure value and the optional form field restoreUnverifiableBackup. The contract check of CI treats a new value in an answer as breaking (rule response-property-enum-value-added, level ERR in the current oasdiff source), and GET database-management/status and operations/{operationId} answer with this enum. The commit therefore carries the trailer API-Breaking-Change: a restore can fail for new reasons; no known client reads the code. Not run here, the tool is not installed.
```

CI job on a cluster

\.github\/workflows\/ci\_chart\.yml

UnchangedCompatible

```text
Runs shellcheck and the changed script; a change under chart/ starts it. The script's effect is seen only there, on a cluster. The pre-push commands check its syntax alone.
```

##### Agreement

None.

##### Not applicable

None.

##### Boundaries

```text
IDatabaseManagementService.RestoreBackup with both confirmations, reached from POST database-management/restore
```

###### Driven ports

```text
IDatabaseManagementProvider, unchanged
```

```text
DatabaseManagementSettings to the frontend DatabaseManagementService to DatabaseManagementController to IDatabaseManagementService; the page and the controller hold no rule about files.
```

###### Failures

####### B5

```text
An old backup was opened and the request does not confirm it
```

Refusal

```text
Failed, BackupNotVerifiable, database unchanged
```

####### B6

```text
An old backup is damaged or has another password, or the file is no backup, also when it decrypts correctly to something that is no zip
```

Refusal

```text
Failed with today's texts and no code, so no question
```

##### Observations

None.

##### Equality

None.

##### Constructors

None.

##### Laws

###### L4

```text
A new backup whose first 16 bytes were changed or removed is refused, also with Restore anyway, and never brings up the question.
```

Invariant

Infrastructure

DatabaseManagementService

###### Treatment

Broad

###### Generator

```text
A new backup with one changed marker byte, or cut by 1 to 118 bytes at its start
```

one small backup\, about 100 alterations

A fixed list of seeds\; seed and case are printed when a case fails

###### Must include

```text
the first byte changed
```

```text
the marker removed
```

```text
the whole header removed
```

one alteration per case

```text
None in the library sense: cases run from the smallest content upwards, so the first failure is the smallest one
```

```text
FailureCode is empty and the provider's RestoreBackup was not called
```

```text
A reader that calls every file without the marker an old backup asks the question here. This law does not catch a reader that asks after decrypting and before unpacking: noise nearly always fails at the padding already (all but 44 of 20000 files in a trial). The case of L5 with content that is no zip catches that one.
```

###### Evidence

None.

###### L5

```text
The answer to a restore depends on the kind of file and the two confirmations only.
```

Invariant

Infrastructure

DatabaseManagementService

###### Treatment

Finite

###### Cases

```text
old, none given: BackupNotVerifiable
```

```text
old, credentials readable, restore anyway: Completed
```

```text
old, credentials unreadable, restore anyway: CredentialsUnreadable
```

```text
old, credentials unreadable, both given: Completed without credentials
```

```text
old, only the credentials confirmation given: BackupNotVerifiable
```

```text
encrypted correctly the old way and the right password, but the content is no zip, none given: today's text that it is not a valid backup, no code
```

```text
new, unchanged, restore anyway given: Completed as without it
```

```text
new, changed, restore anyway given: BackupChanged
```

```text
old, wrong password, restore anyway given: today's text, no code
```

```text
Few combinations; each is one row at the service port.
```

###### Evidence

None.

##### Refuted

None.

##### Claims

None.

##### States

None.

##### Models

None.

##### Closure

None.

##### Risks

###### Y4

Bypass

```text
An attacker swaps a new backup for a changed copy of an old one made with the same password
```

```text
The administrator is asked before anything is restored
```

```text
The restore after Restore anyway
```

```text
A restore of an unverifiable file without a question
```

```text
The old format cannot show a change; the administrator decides
```

administrator

##### Architectural tests

None.

##### Contract tests

###### T4

```text
The real SQLite and Postgres backup files of 2026-03-24 ask first and then restore through the service. Needs the secret password CI holds; without it the test is skipped, as today.
```

Backup files made before format version 1

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Services\/Implementation\/TestData\/Lighthouse\_Backup\_2026\-03\-24\_sqlite\.zip

Lighthouse\.Backend\/Lighthouse\.Backend\/Platform\/DatabaseManagement\/OldBackupFile\.cs

```text
BackupNotVerifiable without the confirmation; with it the provider receives manifest.json and the database file or dump
```

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsFromMarch2026StillRestoreTest\.cs

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests/Lighthouse.Backend.Tests.csproj --filter '(FullyQualifiedName~BackupsFromMarch2026StillRestoreTest)&TestCategory!=JiraIntegration&TestCategory!=LinearIntegration&TestCategory!=AdoIntegration&TestCategory!=ServiceNowIntegration&TestCategory!=GithubIntegration'
```

## ADRs

- 019 Backups are sealed in a versioned format with a salt of their own and are verified in full before a restore — Proposed
