---
title: Installation and Configuration
layout: home
nav_order: 2
has_children: true
---

# Installation

Lighthouse is available in two editions: **Standalone** and **Server**.

## Which Version Should I Use?

**Choose Standalone if:**
- You want to try Lighthouse for the first time
- You are the only person using Lighthouse on this machine
- You want a simple, native desktop experience with built-in automatic updates
- You do not need to share your instance with other users or access it from another machine
- You are on macOS (the Server edition is not available for macOS)

**Choose Server if:**
- Multiple people need access to the same Lighthouse instance simultaneously
- You want to host Lighthouse centrally (on a server, VM, or container)
- You need features like PostgreSQL, custom certificates, or running as a background service
- You want to run Lighthouse via Docker

---

## Standalone Edition

The Standalone edition is a native desktop application for **Windows, macOS, and Linux**. It installs and runs like any other app — no network configuration or server setup required. Updates are handled automatically in the background.

{: .note}
**Constraints:** The Standalone edition uses a local SQLite database stored on your machine. Only one Lighthouse database can exist per system, and the instance is not accessible from other machines or by other users.

See [Standalone Installation](./standalone.html) for platform-specific downloads and instructions.

---

## Server Edition

The Server edition runs as a web server accessible from any browser. It supports multiple simultaneous users, PostgreSQL, Docker, and advanced configuration options. It is available for **Windows**, **Linux**, and **Docker**.

See [Server Installation](./server.html) for all options including Docker setup and running as a background service.

---

## Upgrading to the release that puts Teams and Portfolios in one table

On its first start, this release moves every Team and every Portfolio into one table. **Plan a short outage:** Lighthouse
does not answer while the move runs, usually for less than a minute, longer on a large database. Before you upgrade:

- **Take a backup** under *Settings → System → Database* (see [Database Management](../settings/databasemanagement.html#backup)).
  The backup does not hold the encryption key. Keep the key folder (or the key you configured) as well.
- On Kubernetes, read [Upgrading to chart 0.1.27](./kubernetes.html#upgrading-to-chart-0127-teams-and-portfolios-move-into-one-table) first:
  the API is down during the upgrade, and an existing install runs one command before it.

**How to tell it worked:** `/health/ready` answers, and the Overview shows as many Teams and Portfolios as before.

**Going back:** install the previous release **and** restore the backup at once. Installing the previous
release alone looks fine and is wrong: the old release reads its old tables, shows your Teams and
Portfolios as they were at the upgrade, and saves into tables the new release never reads.

**If an upgrade on SQLite stops half-way** and Lighthouse no longer starts: install the previous release,
move the database file away but **keep the key folder** next to it, start Lighthouse, and restore the
backup. A backup does not hold the key, so without the key folder the stored credentials cannot be read.

---

# Configuration
Once you have successfully installed Lighthouse, check out the [Configuration Options](./configuration.html) to see all configuration options (like using custom certificates).