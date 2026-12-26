# Product brief: story\-6758\-verified\-backups

## Request

```text
Backups use a random salt and are verified before restore. Backups are encrypted with AES, with a key derived from the backup password. Two weaknesses: No integrity check: plain AES-CBC without a MAC. A changed file is only noticed if decryption or unzip happens to fail. Fixed salt: the key derivation uses the same salt for every backup and every instance. Fix: authenticated encryption (AES-GCM, or AES-CBC plus HMAC) and a random salt per backup, stored in the file header. Restore verifies the backup before it replaces the database. Old backups can still be restored.
```

## Work

M

```text
A backup that was changed after it was made is never restored unnoticed, and guessing the password of one backup does not help with another
```

### Rework

None.

## Promises

### P1

Outcome

```text
A new backup restores with its password and brings back the data it was made from
```

#### Amendment

None.

### P2

Outcome

```text
Two backups made with the same password use different random salts, so work spent on guessing the password of one cannot be reused for the other
```

#### Amendment

None.

### P3

Scenario

```text
A changed new backup is refused
```

```text
a new backup of which any part was changed, cut off, reordered or added to after it was made
```

```text
an administrator restores it with the right password
```

```text
the restore fails before anything in the database is changed
```

#### Amendment

None.

### P4

Scenario

```text
A wrong password is named as such
```

```text
an unchanged new backup
```

```text
an administrator restores it with a wrong password
```

```text
the message says that the password is wrong, and nothing in the database is changed
```

#### Amendment

None.

### P5

Scenario

```text
A changed file is named as such
```

```text
a new backup whose content was changed or cut off, with its header intact
```

```text
an administrator restores it with the right password
```

```text
the message says that the backup was changed or is damaged, not that the password is wrong
```

#### Amendment

None.

### P6

Scenario

```text
An old backup asks first
```

```text
a backup made before this change, and its right password
```

```text
an administrator restores it
```

```text
the restore stops with nothing changed and says that this backup is from an older version and cannot be verified, with the choice to cancel or restore anyway
```

#### Amendment

None.

### P7

Scenario

```text
An old backup can still be restored
```

```text
the warning about an old backup
```

```text
the administrator chooses to restore anyway
```

```text
the data of the old backup is restored; if its stored credentials cannot be read, the existing question about them still comes first
```

#### Amendment

None.

### P8

Scenario

```text
A new backup is never taken for an old one
```

```text
a new backup whose header was changed or removed
```

```text
an administrator restores it
```

```text
the restore fails with nothing changed, and restore anyway is not offered
```

#### Amendment

None.

## Scope

```text
The file format of new backups, verification before restore, the two failure messages, the warning for old backups, a higher cost per password guess, and the documentation of all of it
```

```text
A minimum length or any other rule for backup passwords
```

```text
Opening a new backup in an older Lighthouse version
```

```text
Converting old backup files to the new format; a new backup replaces them
```

```text
The encryption of stored credentials in the database
```

## Decisions

```text
An old backup cannot be verified; restoring one warns first and needs an explicit restore anyway
```

#### Status

Confirmed


```text
For new backups a wrong password and a changed file get two separate messages
```

#### Status

Confirmed


```text
No rule for backup passwords; the key derivation cost is raised instead and the documentation advises a long password
```

#### Status

Confirmed


```text
Quantum-safe encryption where needed and possible: 256-bit symmetric keys. No public-key encryption is involved, so no post-quantum key exchange applies
```

#### Status

Confirmed


```text
Older Lighthouse versions need not open new backups; new versions must open old ones
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
An administrator creates a backup and restores it; the same file, changed in any place, is refused with nothing changed, and a wrong password is told apart from a changed file
```

#### Promises

P1

P2

P3

P4

P5

#### Depends on

None.

#### Slice work

None.

### S2

```text
An administrator restores a backup from an older version: Lighthouse warns that it cannot be verified, and restores it after restore anyway
```

#### Promises

P6

P7

P8

#### Depends on

S1

#### Slice work

None.
