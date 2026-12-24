---
title: Server Installation
layout: home
parent: Installation and Configuration
nav_order: 2
has_children: true
---

The Server edition runs as a web server accessible from any browser. It supports multiple simultaneous users, PostgreSQL, Docker, and advanced configuration options.

{: .note}
The Server edition is available for **Windows** and **Linux** only. macOS users should use Docker or the [Standalone edition](./standalone.html) instead.

The recommended way to run Lighthouse is via [Docker](#docker). If you prefer, you can also run the binary directly on Windows or Linux.

## Supported Platforms

| | Windows | Linux | Docker |
|---|---|---|---|
| **Binary** | ✅ | ✅ | — |
| **Docker** | ✅ | ✅ | ✅ |

---

## Binary Installation

All packages include everything — no prerequisites required. Download the latest version through [our Website](https://letpeople.work).

### Windows

1. Download the latest `Lighthouse.exe` from [our Website](https://letpeople.work).
2. The Windows binary is code signed. Simply double-click the executable to start Lighthouse.
3. The app will open a terminal window showing log messages.
4. By default, Lighthouse runs on:
	- HTTP:  http://localhost:5000

You should see the (empty) landing page:
![Landing Page](../assets/installation/landingpage.png)

### Linux

1. Download the latest Lighthouse release for Linux from [our Website](https://letpeople.work).
2. Extract the archive to your desired location.
3. If the `Lighthouse` file is not executable, make it so:
	```bash
	sudo chmod +x Lighthouse
	```
4. Open a terminal, navigate to the Lighthouse directory, and run:
	```bash
	./Lighthouse
	```
5. By default, Lighthouse runs on:
	- HTTP:  http://localhost:5000

You should see the (empty) landing page:
![Landing Page](../assets/installation/landingpage.png)

---

## First Start

A new instance shows a **Get Started** panel on the Overview. Its first line says how the levels fit together in your organization's words, with the seeded words: *Teams work on Work Items, which roll up into Features of Portfolios.* A System Administrator with a [Premium license](../licensing/licensing.html#licensed-features) sees a **Rename in Organization** link that opens [Structure & terms](../settings/terminology.html#rename-a-level).

The panel then leads you through three steps: connect a Work Tracking System, add a Team, and add a Portfolio.

While no Portfolio exists, a System Administrator is also asked *Do you also group Teams into Portfolios?* Choose **Yes, Teams and Portfolios** to keep both levels. Choose **Teams only** to remove the level above; the panel then drops the Portfolio step. You can add the level back later in [Structure & terms](../settings/terminology.html#work-with-teams-only). *Yes* saves nothing, so the panel asks again after a reload until a Portfolio exists.

---

## Docker

The easiest way to run Lighthouse is via Docker. Lighthouse is available as a container hosted in the [GitHub Container Registry](https://github.com/LetPeopleWork/Lighthouse/pkgs/container/lighthouse):

```bash
docker pull ghcr.io/letpeoplework/lighthouse:latest
```

### Available Tags
- `latest`: Latest released version (if you want to keep using the "latest and greatest")
- `dev-latest`: Newest features currently in development (potentially less stable)
- Specific version tags (e.g., `25.1.10.1012`): Pin to a specific version (recommended for production)
- Check [packages](https://github.com/LetPeopleWork/Lighthouse/pkgs/container/lighthouse) for all available versions

### Prerequisites

If you don't have Docker installed, you can find installation instructions in the [Docker docs](https://docs.docker.com/get-started/get-docker/).

### Running Lighthouse

```bash
docker run -d -p 8080:80 -v lighthouse-data:/app/data -v lighthouse-logs:/app/logs -e "Database__ConnectionString=Data Source=/app/data/LighthouseAppContext.db" ghcr.io/letpeoplework/lighthouse:latest
```

This will:
- Map host port 8080 to container port 80 (HTTP)
- Keep the database, the key that encrypts your credentials, and the logs in Docker volumes that outlive the container

{: .important}
The `lighthouse-data` volume holds more than the database. On its first start Lighthouse creates the key that encrypts your stored credentials and keeps it in a folder beside the database file — `/app/data/keys` on this command. Both have to be on the same volume. Recreate the container without it and the database goes with it; restore a backup that has the database but not the key folder and it is worse, because everything looks intact while every stored credential has become unreadable. Back the two up together, or supply the key yourself with `Encryption__Key` so the container has nothing of its own to lose — see [Encryption Key](./configuration.html#encryption-key).

{: .important}
Use Docker volumes, not folders from your machine. The image runs as a non-root user, so a bind mount like `-v ".:/app/data"` is a directory it is not allowed to write: Lighthouse stops with `Access to the path '/app/data/keys' is denied.` A bind mount for the logs fails more quietly — Lighthouse starts, says it is logging to `/app/logs`, and writes nothing there. Both are why the command above names volumes.

Lighthouse then answers on `http://localhost:8080`. For HTTPS, mount [your own certificate](./configuration.html#certificate) or put a reverse proxy in front. You need one of them if people [sign in](./authentication.html#signing-in-needs-https) from another machine.

You can find more information on the configuration options under [Configuration](./configuration.html).

---

## Updating Lighthouse

If a new version is released, you will see an indicator in the lower right corner of the footer. Clicking it opens a dialog that names the newest version and loads the release notes for all newer versions. If the release notes cannot be loaded, the dialog says so and offers **Retry**.

{: .note }
Published packages do not include the database — your data is preserved across updates. Lighthouse always supports migrations to newer versions.

{: .recommendation}
We recommend staying on the latest version. We continuously update Lighthouse with new features and bug fixes, and only offer support on the latest version.

### Updating from a Version with a built-in Certificate

Versions up to v26.12.23.1 shipped a certificate for HTTPS. Its private key is public, so it protected nothing, and later versions do not ship it. If you use your own certificate or a reverse proxy, nothing changes. Otherwise it depends on how you run Lighthouse:

| You run Lighthouse | After the update |
|---|---|
| With Docker | Port 443 no longer answers. Use the HTTP port, mount your own certificate, or put a reverse proxy in front. |
| On Windows or Linux, updated from within the app | Your settings and the old certificate file stay. If you set an HTTPS address, it keeps working, and a warning asks you to replace the certificate. |
| On Windows or Linux, files replaced by hand | The packaged `appsettings.json` names no certificate, so HTTPS is off. To use HTTPS, set your own certificate. |
| With the Helm chart on Kubernetes | Nothing changes. The Ingress provides HTTPS. |

If an address of Lighthouse changes from `https` to `http` or gets another port, also correct it where you wrote it down: bookmarks, `Lighthouse:BaseUrl`, `Authentication:AllowedOrigins`, the redirect address at your identity provider, and the target of your reverse proxy.

See [Certificate](./configuration.html#certificate) for how to set up your own.

### Binary: Automatic Update

On Windows and Linux, Lighthouse supports automatic updates directly from within the app.

{: .note }
An automatic update **keeps your `appsettings.json`**, so settings you changed survive it. The two update paths differ here: replacing the files by hand overwrites that file with the one from the package.

### Binary: Replace Files

You can replace the files in the directory manually. Download and extract the latest version, then copy/paste into your Lighthouse folder, overriding all existing files.

{: .note }
This overwrites `appsettings.json` with the packaged one. If you changed anything in it — a port, a certificate path, a database connection string — take a copy first and put your changes back afterwards.

{: .note }
Stop Lighthouse before replacing files to avoid conflicts.

### Docker

Pull the latest container image:

```bash
docker pull ghcr.io/letpeoplework/lighthouse:latest
```

{: .note}
Automatic in-app updates are not supported on Docker. Use `docker pull` to update.

---

## Troubleshoot Startup Issues

If Lighthouse is not available on the expected port after following the instructions, inspect the logs in the terminal and look for an `Error`.

{: .note}
You can share logs via our [Slack Channel](https://join.slack.com/t/let-people-work/shared_invite/zt-38df4z4sy-iqJEo6S8kmIgIfsgsV0J1A) for support.

#### Address already in use
```bash
10:26:11 - ERROR - Host: Hosting failed to start
System.IO.IOException: Failed to bind to address http://[::]:5000: address already in use
```
Another application is using the port. This may be another Lighthouse instance. If the port is blocked and you can't change the other application, you can adjust the port Lighthouse uses — see [Configuration Options](configuration.html#http--https-url).

---