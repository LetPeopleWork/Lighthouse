---
title: Database Management
layout: home
parent: System
grand_parent: Settings
nav_order: 2
---

# Database Management

The **Database Management** page (found under *Settings → System → Database*) lets you back up, restore, and clear the Lighthouse database directly from the UI — no command-line access or manual file system operations required.

![Database Management](../assets/settings/databasemanagement.png)

## Operations

### Backup

Creates an encrypted snapshot of the current database and downloads it to your machine as a single `.zip` file.

**How to create a backup:**
1. Enter a password in the *Backup password* field.
2. Click **Create Backup**.
3. The file is downloaded automatically with the name `Lighthouse_Backup_<date>.zip`.

**Keep your password safe.** It is required to restore the backup later. Lighthouse does not store it anywhere and there is no recovery mechanism if you lose it.

**Use a long password.** Somebody who gets hold of the file can try as many passwords as they like, and the password is the only thing that stops them. Lighthouse sets no rule for its length. Several random words, or a password from a password manager, are a good choice.

The backup contains all database content plus a `manifest.json` with metadata (provider name, creation date, app version). It is protected like this:

- It is encrypted with AES-256-GCM, which also shows any later change to the content.
- The key is made from your password with PBKDF2 (SHA-256, 600 000 iterations) and a random salt. Every backup has its own salt, so guessing the password of one backup does not help with another.

The file name ends in `.zip`, but a zip program cannot open the file. Only Lighthouse can, with the password.

{: .important }
> **An older version of Lighthouse cannot open a new backup.** Versions from before this format was introduced answer that the password may be incorrect or the file may be corrupted. If you may need to go back to an older version, keep the backup you made with that version. Backups made by older versions still restore here, after you confirm it.

{: .note }
> **Create a new backup after you upgrade from such a version.** Lighthouse can verify the new one, but not the old ones.

{: .note }
> **The backup does not contain this installation's encryption key.** The credentials stored in your Connections (tokens, OAuth sign-ins) are encrypted with that key, so only an installation that uses the same key can read them after a restore. See [Encryption](encryption.html) for where the key lives and how to move it.

---

### Restore

Replaces the current database with the contents of a previously created backup file. **All existing data is overwritten.**

**How to restore:**
1. Select the `.zip` backup file using the file picker.
2. Enter the password that was used when the backup was created.
3. Click **Restore**.

The file can be up to 512 MB. If Lighthouse runs behind a reverse proxy, the proxy has an upload limit of its own, which is often much lower. Raise it if a large backup is refused.

All running forecasts and background updates are paused until the restart completes.

**Lighthouse checks the whole backup before it changes anything.** If the check fails, the restore stops, your current data stays as it is, and the page shows one of these messages:

| Message | What to do |
|---|---|
| The password is wrong. Nothing has been changed. | Enter the password that was used when this backup was created. |
| This backup was changed or is damaged. Nothing has been changed. | Use another copy of the file, or another backup. The password is not the problem. |
| This backup was changed, is damaged, or was made by a newer version of Lighthouse. Nothing has been changed. | If the backup comes from a newer version, update Lighthouse and restore again. Otherwise use another copy or another backup. |

**A backup from an older version of Lighthouse cannot be checked like this,** because its file does not show whether it was changed. If Lighthouse can open the file, the restore stops, nothing is changed, and a dialog tells you that this backup cannot be verified. You then have two choices:

- **Cancel** — keep your current data.
- **Restore anyway** — restore the backup. Choose this only if you trust where the file comes from.

If Lighthouse cannot open the file, no dialog appears. One message covers a wrong password and a damaged file.

**Before it changes anything, Lighthouse checks the backup's stored credentials.** If the backup holds credentials and this installation's encryption key can read none of them (typically a backup from another installation), the restore stops, nothing is changed, and a dialog explains why. You then have two choices:

- **Cancel** — keep your current data. To restore with the credentials, give this installation the encryption key the backup was made with, then restore again.
- **Restore without credentials** — the restore completes and the unreadable credentials are removed, so Lighthouse can start. Your Connections and their other settings are kept; enter each token again in its Connection.

A backup whose credentials can be read, at least in part, restores without this question.

For a backup from an older version, both dialogs can appear, one after the other. While a restore you confirmed runs, its dialog cannot be closed.

---

### Clear

Removes all data from the database and resets it to a clean state (empty, but fully initialised). This is equivalent to starting with a fresh installation.

A confirmation dialog is shown before any data is deleted.

{: .warning }
> **This is irreversible.** Create a backup first if you want to be able to recover your data.

---

## Concurrent Operations

Only one database operation can run at a time. If a backup, restore, or clear is already in progress, any new request is rejected immediately. In addition, while a database operation is running, all background work (team updates, forecast refreshes, etc.) is paused to prevent data corruption.

The UI shows a warning banner when operations are blocked.

---

## Supported Providers

| Provider | Backup format | Extra tooling required |
|---|---|---|
| **SQLite** | Raw database files (`.db`, `.db-wal`, `.db-shm`) | None — works out of the box; restore and clear write into the open database, so they work on Windows, macOS and Linux while Lighthouse is running |
| **PostgreSQL** | Custom `pg_dump` archive (`lighthouse.pgdump`) | `pg_dump`, `pg_restore`, and `psql` must be installed |

The active provider is shown on the page. You cannot change the provider from this screen — that is controlled by your Lighthouse configuration.

---

## PostgreSQL: Required Tooling

For PostgreSQL installations, the **postgresql-client** tools (`pg_dump`, `pg_restore`, `psql`) must be available on the machine where Lighthouse is running. Without them, backup and restore operations are disabled.

If the tools are missing, the UI shows a warning with a link to [postgresql.org/download](https://www.postgresql.org/download/) where you can install them.

**Docker users:** The official Lighthouse Docker image installs the latest `postgresql-client` from the [PGDG apt repository](https://apt.postgresql.org). Because `pg_dump` is backwards compatible, the latest client works with any supported PostgreSQL server version. No additional steps are required.

**Self-hosted / bare-metal:** Install `postgresql-client` from your OS package manager. If you hit a version mismatch error, install a newer client from the [PGDG repository](https://apt.postgresql.org) to ensure the client version is greater than or equal to the server version.

The exact version detected on the server is displayed on the page next to the provider name when tooling is available.
