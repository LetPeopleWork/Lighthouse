# Acceptance brief: story\-6758\-verified\-backups

## Slices

None.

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

None.
