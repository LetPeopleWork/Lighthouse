# Acceptance brief: story\-6758\-verified\-backups

## Slices

### S1

##### Covers

P1

```text
Restore an unchanged backup, holding more than four full segments, with its password into a database that has a row added later.
```

```text
The restore completes; the database holds exactly the rows and the large data the backup was made from.
```

```text
The administrator gets back what was backed up.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

An\_unchanged\_backup\_restored\_with\_its\_password\_brings\_back\_the\_data\_it\_was\_made\_from

```text
The file format is still the old one; the test on the published format fails then.
```

###### Obligations


##### Covers

P2

```text
Create two backups of one database with the same password and open both with a reader built only from the published format.
```

```text
Both open, name 600000 iterations and hold the data; their salts differ.
```

```text
Work spent on guessing the password of one backup is no use for another, and later versions can read both.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

Two\_backups\_made\_with\_the\_same\_password\_have\_different\_salts\_and\_follow\_the\_published\_format

```text
The salts differ but come from a predictable source instead of a cryptographic one; that is left to code review.
```

###### Obligations


##### Covers

P1

```text
Restore a file written by the independent writer whose archive fills its last segment exactly.
```

```text
The restore completes and brings back the data.
```

```text
Any file of the published format can be restored, whatever its length.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_file\_written\_after\_the\_published\_format\_restores\_even\_when\_its\_last\_segment\_is\_full

None.

###### Obligations


##### Covers

P4

```text
Restore an unchanged backup with another password.
```

```text
Failed, code WrongPassword, text "The password is wrong. Nothing has been changed." Nothing is written to the database and its rows are as before.
```

```text
The administrator knows to look for the right password and that nothing was lost.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_wrong\_password\_is\_named\_as\_such\_and\_nothing\_is\_changed

None.

###### Obligations

None.

##### Covers

P3

P5

```text
Restore, with the right password, a backup with one change: a byte of the first segment changed, a byte of the last segment changed, the end cut off, the last segment removed, a middle segment removed, two segments exchanged, a segment repeated, a segment taken from another backup with the same password, bytes added at the end, a salt byte changed, or cut off inside the header.
```

```text
Each time Failed, code BackupChanged, text "This backup was changed or is damaged. Nothing has been changed." Nothing is written to the database and its rows are as before.
```

```text
The administrator learns that the file is the problem, not the password, and that nothing was lost.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_backup\_changed\_after\_it\_was\_made\_is\_named\_as\_such\_and\_nothing\_is\_changed

```text
A header byte other than the first salt byte is left out of the checksum, or a cut at a segment border other than the last is let through. Every header byte, the 16-byte file and all borders are left to the header and segment tests the design names.
```

###### Obligations






##### Covers

P3

P5

```text
Restore a file sealed with the right key that has an empty last segment after a full one.
```

```text
Failed, code BackupChanged, with the text for a changed or damaged backup. Nothing is written to the database and its rows are as before.
```

```text
A file no Lighthouse writes is refused.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_backup\_with\_an\_empty\_segment\_added\_after\_a\_full\_one\_is\_named\_as\_changed\_and\_nothing\_is\_changed

None.

###### Obligations


##### Covers

P3

```text
Restore a file whose header names format version 2, key derivation 2, 599999 iterations or 10000001 iterations; the last three with a fitting checksum.
```

```text
Failed, code BackupChanged, text "This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed." Nothing is written to the database and its rows are as before.
```

```text
The administrator learns that a newer version may be needed.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_backup\_whose\_header\_this\_version\_does\_not\_know\_may\_come\_from\_a\_newer\_one\_and\_nothing\_is\_changed

```text
Version 0, key derivation 0 or 4294967295 iterations are answered otherwise, or a key is derived before the refusal. Those values are left to the header test the design names, where reading takes no password.
```

###### Obligations




##### Covers

P3

```text
Restore a file whose salt, iterations (600001) or header tag was edited and whose checksum was computed again.
```

```text
Failed, code WrongPassword, text "The password is wrong. Nothing has been changed." Nothing is written to the database and its rows are as before.
```

```text
The edited file is refused; it reads as a wrong password because nobody can tell the two apart without the password.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_header\_edited\_together\_with\_its\_checksum\_reads\_as\_a\_wrong\_password\_and\_nothing\_is\_changed

None.

###### Obligations


##### Covers

P3

```text
Restore a backup whose very first byte was changed.
```

```text
Failed, without a code, with the text any unknown file gets today, which names password and damage together. Nothing is written to the database and its rows are as before.
```

```text
The file is refused like any unknown file, and nothing was lost.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsAreVerifiedBeforeARestoreTest\.cs

A\_backup\_changed\_in\_its\_very\_first\_byte\_is\_refused\_and\_nothing\_is\_changed

None.

###### Obligations

None.

##### Covers

P1

```text
Seal content of 0 and 1 bytes, of one byte under, exactly and one byte over a segment, of exactly two and three segments, and of generated sizes; exchange the result with the independent writer and reader.
```

```text
Each side opens what the other sealed to the same bytes. Not written yet and not observed: this test is written together with the product type, as the design says.
```

```text
A backup of any size comes back whole.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/SealedSegmentsTest\.cs

SealedSegmentsTest

None.

###### Obligations




##### Covers

P3

```text
Make one generated change of each kind, a cut at every segment border included, to sealed content of the same sizes, with the right key.
```

```text
Every changed content is refused. Not written yet and not observed: this test is written together with the product type, as the design says.
```

```text
No change to the content of a backup goes unnoticed, whatever its size.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/SealedSegmentsTest\.cs

SealedSegmentsTest

None.

###### Obligations




##### Covers

P3

```text
Read a header with each of the bytes 17 to 117 changed in turn and the checksum left as it was; read headers with 600000 and 10000000 iterations and a fitting checksum. The same test holds the values the service test leaves out: version 0, key derivation 0, 4294967295 iterations and a file of 16 bytes.
```

```text
Every changed byte reads as changed; both numbers of iterations are accepted. Not written yet and not observed: this test is written together with the product type, as the design says.
```

```text
Damage to the start of a backup is never blamed on the password.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DatabaseManagement\/BackupHeaderTest\.cs

BackupHeaderTest

None.

###### Obligations



##### Covers

P1

```text
Restore the kept version 1 file with its password.
```

```text
The restore completes and hands over the known content. Not written yet and not observed: the kept file is made once by the finished product, as the design says.
```

```text
A backup made today still opens in every later version.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupFormatVersionOneStaysReadableTest\.cs

BackupFormatVersionOneStaysReadableTest

None.

###### Obligations


### S2

##### Covers

P6

```text
An administrator restores a backup made by an older version with its right password and confirms nothing.
```

```text
The restore fails with code BackupNotVerifiable and the agreed text about the older version. The database is unchanged.
```

```text
The administrator reads that this backup cannot be verified before anything is replaced.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

An\_old\_backup\_is\_not\_restored\_before\_the\_administrator\_was\_told\_that\_it\_cannot\_be\_verified

```text
The page ignores the code and shows an error instead of the question; the page tests of this slice cover that.
```

###### Obligations


##### Covers

P7

```text
The same old backup, whose credential this installation can read, is restored with restore anyway.
```

```text
The restore completes and the database holds the rows of the backup, its credential included, and nothing added later.
```

```text
The data of the old backup is back.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

An\_old\_backup\_brings\_back\_its\_data\_when\_the\_administrator\_restores\_it\_anyway

None.

###### Obligations


##### Covers

P7

```text
An old backup whose credentials this installation cannot read is restored with restore anyway only.
```

```text
The restore fails with code CredentialsUnreadable and its existing text. The database is unchanged.
```

```text
The administrator is still asked about the credentials and loses none of them unasked.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

Restoring\_an\_old\_backup\_anyway\_still\_asks\_about\_credentials\_that\_cannot\_be\_read\_here

None.

###### Obligations


##### Covers

P7

```text
The same backup is restored with both questions confirmed.
```

```text
The restore completes; the data and the connection are back and the unreadable credential is empty.
```

```text
The administrator gets the data back and enters the credential again.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

An\_old\_backup\_is\_restored\_without\_its\_unreadable\_credentials\_once\_both\_questions\_are\_confirmed

None.

###### Obligations


##### Covers

P6

P7

```text
The same backup is restored with only the question about the credentials confirmed.
```

```text
The restore fails with code BackupNotVerifiable and the agreed text. The database is unchanged.
```

```text
Agreeing to lose credentials never skips the warning about an old backup.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

Agreeing\_to\_lose\_unreadable\_credentials\_does\_not\_confirm\_that\_an\_old\_backup\_cannot\_be\_verified

None.

###### Obligations


##### Covers

P6

```text
A text that is no zip, encrypted the way old backups were and with the right password, is restored without a confirmation.
```

```text
The restore fails with the existing text that the file is not a valid backup and without a code. The database is unchanged.
```

```text
The administrator is not offered to restore a file that is no backup.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

A\_file\_with\_the\_right\_password\_that\_holds\_no\_backup\_is\_refused\_without\_a\_question

None.

###### Obligations


##### Covers

P7

```text
An old backup is restored with a wrong password and restore anyway.
```

```text
The restore fails with one of the two existing texts for a file that cannot be opened and without a code. The database is unchanged.
```

```text
Restore anyway does not hide that the password does not fit.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

Restoring\_an\_old\_backup\_anyway\_does\_not\_help\_with\_a\_wrong\_password

None.

###### Obligations


##### Covers

P7

```text
An unchanged new backup is restored with restore anyway.
```

```text
The restore completes as it does without that confirmation, and the database holds the rows of the backup.
```

```text
A confirmation that was not needed does no harm.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

An\_unchanged\_new\_backup\_is\_restored\_also\_when\_restore\_anyway\_was\_confirmed

None.

###### Obligations


##### Covers

P8

```text
A new backup with one changed content byte is restored with restore anyway.
```

```text
The restore fails with code BackupChanged and its existing text. The database is unchanged.
```

```text
Restore anyway never brings a changed new backup into the database.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

A\_changed\_new\_backup\_is\_refused\_also\_when\_restore\_anyway\_was\_confirmed

None.

###### Obligations


##### Covers

P8

```text
A new backup without its marker and one without its whole header are restored, each with and without restore anyway; one with its first byte changed is restored with it. The first byte without the confirmation is already covered by the scenario about the very first byte in the oracle of S1.
```

```text
Each restore fails with one of the two existing texts for a file that cannot be opened and without a code. The database is unchanged.
```

```text
The administrator is told that the file cannot be opened, and restore anyway is not offered.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

A\_new\_backup\_that\_lost\_its\_marker\_is\_refused\_and\_never\_taken\_for\_an\_old\_one

```text
The question is asked after decrypting and before unpacking: noise fails at the padding first. The scenario with a text that is no zip catches that.
```

###### Obligations




##### Covers

P8

```text
100 altered copies of one new backup, drawn with a fixed seed: every marker byte after the first changed, with and without restore anyway, and 70 different cuts of 1 to 117 bytes at the start, with the two answers in turn.
```

```text
Every restore fails without a code, and the database is unchanged after all of them.
```

```text
However the start of a new backup was damaged, it is refused and never called an old one.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

However\_the\_start\_of\_a\_new\_backup\_is\_changed\_or\_cut\_it\_is\_refused\_and\_never\_taken\_for\_an\_old\_one

None.

###### Obligations


##### Covers

P6

P7

```text
The real backup files of 2026-03-24 are restored without and then with restore anyway. Needs the password CI holds.
```

```text
First BackupNotVerifiable; then the provider receives the manifest and the database file or dump.
```

```text
Backups people already have still restore after the warning.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/BackupsFromMarch2026StillRestoreTest\.cs

BackupsFromMarch2026StillRestoreTest

None.

###### Obligations


##### Covers

P6

```text
The new choice about an unverifiable backup is added to the platform lane.
```

```text
The membership map lists it with its area; a type without a row fails the test.
```

```text
No visible change; the warning about an old backup arrives without weakening how backups are kept apart from the rest.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneMembershipArchUnitTest\.cs

PlatformLaneMembershipArchUnitTest

None.

###### Obligations


##### Covers

P6

```text
The restore asks its new question inside the platform lane.
```

```text
The lane keeps its dependency directions; a new edge to a context fails the test.
```

```text
No visible change; the warning about an old backup arrives without weakening how backups are kept apart from the rest.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformLaneBoundariesArchUnitTest\.cs

PlatformLaneBoundariesArchUnitTest

None.

###### Obligations


##### Covers

P6

```text
The restore reads old backups and asks about them.
```

```text
Only the named files catch a cryptographic failure, and each named file really does.
```

```text
No visible change; the warning about an old backup arrives without weakening how backups are kept apart from the rest.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SecretReadPathSourceStructureTest\.cs

SecretReadPathSourceStructureTest

None.

###### Obligations


##### Covers

P6

```text
The restore reads old backups and asks about them.
```

```text
Rules and lists name each moved type only in its new place.
```

```text
No visible change; the warning about an old backup arrives without weakening how backups are kept apart from the rest.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/PlatformDatabaseAndSeedingLayoutArchUnitTest\.cs

PlatformDatabaseAndSeedingLayoutArchUnitTest

None.

###### Obligations


##### Covers

P7

```text
An old backup whose credentials this installation cannot read is restored with its right password and no confirmation.
```

```text
The restore fails with code BackupNotVerifiable and the agreed text, not with the question about the credentials. The database is unchanged.
```

```text
The administrator first reads that the backup cannot be verified, and only then is asked to give up credentials.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/DatabaseManagement\/OldBackupsAskBeforeARestoreTest\.cs

The\_question\_about\_an\_old\_backup\_comes\_before\_the\_one\_about\_its\_unreadable\_credentials

None.

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
An administrator creates a backup with a password, changes the data, and restores that backup unchanged with the same password. The restore succeeds and the data is again what it was when the backup was made: later changes are gone and removed items are back.
```

```text
The oracle sees the data it chose to put in and compare, on one instance and database type and at a small size. It does not show that every kind of data, stored credentials, or a large backup come back.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
Two backups made with the same password, from the same data, do not share their salt: the two downloaded files differ where the salt is stored, and each one restores with that password.
```

```text
Two files cannot show that salts are random or never repeat over many backups, and a difference in the files does not by itself show what work an attacker can reuse.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A new backup that was changed anywhere, cut off, had parts reordered or had content added is refused when restored with the right password. No success is reported, the data is the same afterwards as before, and Restore anyway is not offered.
```

```text
Only the alterations that were tried are seen, not every byte or every way to alter a file. Data that is not looked at before and after could have changed unnoticed.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
Restoring an unchanged new backup with a wrong password shows 'The password is wrong. Nothing has been changed.' and the data stays as it was. The same file then restores with the right password.
```

```text
It does not show what an administrator is told for an empty or unusual password, or whether the page is left ready for a second try after other failures.
```

None.

None.

None.

#### E5

##### Promises

P5

P3

```text
When the content of a new backup was changed or cut off and its header is intact, restoring it with the right password shows 'This backup was changed or is damaged. Nothing has been changed.' It does not say that the password is wrong.
```

```text
Only the damage places that were tried are seen. Damage in a large file far from its start, or a file cut off during upload, may not be covered.
```

None.

None.

None.

#### E6

##### Promises

P8

P3

```text
A new backup whose header was changed or removed never leads to the old-backup warning and never offers Restore anyway: the restore fails, the data stays as it was, and no success is reported. A header that this version does not accept, for example from a newer version, shows 'This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed.'
```

```text
The oracle tries some header alterations only. A header so damaged that the file no longer looks new gets the older, less precise message, and a header altered on purpose may read as a wrong password.
```

None.

None.

None.

#### E7

##### Promises

P6

```text
Restoring a backup made by an older version with its right password stops with a dialog titled 'This backup cannot be verified'. It says that an older version made it without protection against changes, that nothing has been changed yet, and to restore only from a trusted source, with the buttons Cancel and Restore anyway. The data is unchanged while the dialog is open and after Cancel.
```

```text
It sees old backup files that the test supplies, not every earlier release or database type. It does not show whether an administrator understands the risk from the text.
```

None.

None.

None.

#### E8

##### Promises

P7

```text
After Restore anyway on the old-backup warning, the data of the old backup is restored. If its stored credentials cannot be read here, the existing question about them appears after this warning and before anything is changed, and cancelling it leaves the data as it was.
```

```text
An old backup cannot be checked for tampering, so a successful restore does not show that the file is what was backed up. Only the supplied old files and credential cases are seen.
```

None.

None.

None.

#### E9

##### Promises

P7

P6

```text
In the browser, while a backup is checked and restored, the pressed button (Restore or Restore anyway) shows the loading state, and Cancel, Escape and a click outside the dialog do not close the dialog.
```

```text
A capture of a slowed restore does not show behaviour on a lost connection, a very long restore, or a page reload while it runs.
```

None.

None.

None.

#### E10

##### Promises

P2

P6

```text
The user documentation tells an administrator to choose a long backup password, and that a backup from an older version cannot be verified and asks before it is restored.
```

```text
Text in the documentation does not show that an administrator finds or follows it, or that the published page matches the released product.
```

no

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
backups-show unchanged (SQLite, demo data, throwaway instance): two backups with one password; data changed (Connection added, unit Team Zenith removed); wrong password gave Failed/WrongPassword 'The password is wrong. Nothing has been changed.' with data unchanged; the right password then gave Completed, Team Zenith was back and the added Connection gone; data changed again and the second backup gave Completed with the same original data.
```

### E2

met

#### Observations

```text
backups-show unchanged: both downloaded files start with 'LighthouseBackup'; salt bytes 22-53 are c844f406...e1b7 and ef86b252...7262 (different); each file restored with the one password.
```

```text
backups-show unchanged (SQLite, demo data, throwaway instance): two backups with one password; data changed (Connection added, unit Team Zenith removed); wrong password gave Failed/WrongPassword 'The password is wrong. Nothing has been changed.' with data unchanged; the right password then gave Completed, Team Zenith was back and the added Connection gone; data changed again and the second backup gave Completed with the same original data.
```

### E3

met

#### Observations

```text
backups-show changed: new backup of 9 parts, restored with right password after each change: one bit at first/middle/last content byte, last 10 bytes cut, last part cut, all after header cut, first two parts exchanged, second part removed, first part repeated, 10 bytes added. Every one Failed/BackupChanged 'This backup was changed or is damaged. Nothing has been changed.' and data (units, Connections) the same. Unchanged file for comparison: Completed.
```

```text
backups-show changed, header: salt bit and check-value bit gave 'changed or is damaged'; format version 2, unknown key derivation and 1-iteration cost gave 'This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed.'; another salt with fitting checksum gave 'The password is wrong'; first byte changed, header removed, first 16 bytes removed (and first byte changed sent with the old-backup confirmation) gave Failed, no code, 'Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted.' None gave Completed or BackupNotVerifiable; data the same every time.
```

```text
backups-show screen (real browser): wrong password, changed file and newer-version file each showed 'Restore operation is Failed' plus its own message ('The password is wrong. Nothing has been changed.' / 'This backup was changed or is damaged. Nothing has been changed.' / '...newer version...'); no dialog for any of them; data unchanged.
```

### E4

met

#### Observations

```text
backups-show unchanged (SQLite, demo data, throwaway instance): two backups with one password; data changed (Connection added, unit Team Zenith removed); wrong password gave Failed/WrongPassword 'The password is wrong. Nothing has been changed.' with data unchanged; the right password then gave Completed, Team Zenith was back and the added Connection gone; data changed again and the second backup gave Completed with the same original data.
```

```text
backups-show screen (real browser): wrong password, changed file and newer-version file each showed 'Restore operation is Failed' plus its own message ('The password is wrong. Nothing has been changed.' / 'This backup was changed or is damaged. Nothing has been changed.' / '...newer version...'); no dialog for any of them; data unchanged.
```

### E5

met

#### Observations

```text
backups-show changed: new backup of 9 parts, restored with right password after each change: one bit at first/middle/last content byte, last 10 bytes cut, last part cut, all after header cut, first two parts exchanged, second part removed, first part repeated, 10 bytes added. Every one Failed/BackupChanged 'This backup was changed or is damaged. Nothing has been changed.' and data (units, Connections) the same. Unchanged file for comparison: Completed.
```

```text
backups-show screen (real browser): wrong password, changed file and newer-version file each showed 'Restore operation is Failed' plus its own message ('The password is wrong. Nothing has been changed.' / 'This backup was changed or is damaged. Nothing has been changed.' / '...newer version...'); no dialog for any of them; data unchanged.
```

### E6

met

#### Observations

```text
backups-show changed, header: salt bit and check-value bit gave 'changed or is damaged'; format version 2, unknown key derivation and 1-iteration cost gave 'This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed.'; another salt with fitting checksum gave 'The password is wrong'; first byte changed, header removed, first 16 bytes removed (and first byte changed sent with the old-backup confirmation) gave Failed, no code, 'Failed to decrypt the backup file. The password may be incorrect or the file may be corrupted.' None gave Completed or BackupNotVerifiable; data the same every time.
```

```text
backups-show screen (real browser): wrong password, changed file and newer-version file each showed 'Restore operation is Failed' plus its own message ('The password is wrong. Nothing has been changed.' / 'This backup was changed or is damaged. Nothing has been changed.' / '...newer version...'); no dialog for any of them; data unchanged.
```

### E7

met

#### Observations

```text
backups-show screen: old backup with right password opened dialog 'This backup cannot be verified' with texts 'It was made by an older version of Lighthouse, which did not protect backups against changes. Nothing has been changed yet.' and 'Restore it only if you trust where the file comes from.', buttons Cancel and Restore anyway; data unchanged while open and after closing by Cancel, by Escape and by click outside.
```

### E8

met

#### Observations

```text
backups-show old and screen: Restore anyway restored the old backup's data (Team Zenith back). Old backup with credentials of another key: first the cannot-verify dialog, then 'Stored credentials in this backup cannot be read' (Cancel / Restore without credentials); cancelling it left data unchanged (no 'Tracker with a token' Connection); confirming both gave Completed with that Connection. Old build used: commit ee0a02d07. Wrong password on an old backup gave the generic decrypt message, no dialog.
```

### E9

met

#### Observations

```text
backups-show screen with the answer held back: Restore Backup button spinner and disabled; Restore anyway button and Restore without credentials button spinner and disabled, Cancel not pressable, dialog stayed open after click on Cancel, Escape and click outside; all then ended Completed.
```

### E10

met

#### Observations

```text
backups-show docs: databasemanagement.md says 'Use a long password' with the reason; says a backup from an older version cannot be checked, the restore stops with nothing changed and a dialog offers Cancel or Restore anyway; lists the three refusal messages with what to do.
```
