# Story 6760: ship no TLS certificate

ADO Story 6760. The request is in `handoff.json`; where it came from is left out there.

DISCOVER and DIVERGE were skipped by the maintainer on 2026-12-24.

## DISCUSS (2026-12-24)

### Who and why

A person who installs Lighthouse for others no longer gets HTTPS that only looks safe. The private key of the shipped
certificate is in the public repository, so anyone can read or impersonate that connection.

### What is true today

- The shipped certificate expired on 1 January 2026. Its users already click through a browser warning.
- `examples/sqlite/certs/MyCustomCertificate.key` is a second public private key. It goes too.
- An update from inside Lighthouse copies the new files over the old ones and keeps `appsettings.json`. The old
  certificate file and the setting that names it both survive it.
- No E2E run uses Lighthouse's own HTTPS. Two auth runs use `http://localhost`; the proxy run gets HTTPS from Traefik.
- The session cookie is HTTPS-only. Browsers make an exception for `localhost`.

### Maintainer decisions

| # | Decision | Status |
|---|---|---|
| M1 | Lighthouse only stops shipping the certificate. An install that still has the old file keeps its HTTPS and gets a start-up warning that the key is public. | Confirmed |
| M2 | Settings that name the old default path without a file there count as no certificate: HTTP only, and Lighthouse starts. | Confirmed |
| M3 | A configured own certificate that cannot be used stops the start. The log names the file and the reason. | Confirmed |
| M4 | The session cookie stays HTTPS-only. The documentation and the start-up log say that sign-in needs HTTPS. | Confirmed |
| M5 | CI gets no certificate and no HTTPS run. A backend test makes its own certificate. This replaces that sentence of the Story. | Confirmed |
| M6 | DESIGN and DEVOPS run now. The work holds after DEVOPS; DELIVER does not start. | Confirmed |

### Cases looked at

No model was run. Start-up reads the settings once, nothing happens at the same time, and the cases fit in one table.

| Settings name | File | HTTPS | Start | Log |
|---|---|---|---|---|
| nothing | – | off | yes | HTTPS is off, and how to turn it on |
| own certificate | usable | on | yes | as today |
| own certificate | missing, unreadable or wrong password | – | **no** | the file and the reason, never the password |
| old default path | missing | off | yes | HTTPS is off |
| old default path | still there | on | yes | warning: the key is public, replace it |

With authentication on, each "HTTPS is off" line adds that sign-in from another machine needs HTTPS.

### Who notices the change

| Install | After the update |
|---|---|
| Windows or Linux, updated from inside Lighthouse | Nothing breaks; a warning in the log |
| Files replaced by hand | HTTP only, because the new settings name no certificate |
| Docker without an own certificate | The HTTPS port no longer answers. This is the breaking change for the release note. |
| Kubernetes chart | Nothing; HTTPS ends at the Ingress |
| Desktop app | Nothing; it only uses HTTP on the same machine |

### Scope

In: the shipped certificate and the example key, when the HTTPS address opens, the start-up log, the chart port, HTTPS
in development, the documentation and the examples.

Out: a CI certificate, deleting the old file from existing installs, expired own certificates (served as today),
reloading a certificate while running, redirecting HTTP to HTTPS, removing the old certificate from the Git history.

### Slices

| Slice | What it delivers | Depends on |
|---|---|---|
| S1 | A new install, image, example or chart carries no certificate and starts HTTP only with a log line; with an own certificate it also answers over HTTPS | – |
| S2 | Updated and wrongly configured installs behave as in the table above, the log tells them what to do, and the documentation is rewritten | S1 |

S1 is the walking skeleton. Both slices ship in one release: S1 alone would leave updated installs without M2.

### Questions for DESIGN

- Does a certificate set through the web server's own settings (`Kestrel:Certificates`, or an endpoint's `Certificate`)
  count as configured? Today it can work, and it must not be switched off by accident.
- How is the old certificate recognised: by its path, its fingerprint, or both? A container can name it by its full path.
- What does development do on a machine without an ASP.NET dev certificate?
- Which host-starting tests cover start-up today, and can they move down?

### DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | None. No action, page or data is added. |
| Lighthouse-Clients CLI / MCP | N/A, because no API route or DTO changes. A client that calls the HTTPS address of a Docker install needs the new address; the release note says so. |
| Website marketing surface | N/A, because it is a security improvement; the release notes are its place. |
| Context map | No bounded context. It is start-up and packaging, in the platform lane of ADR-270. No new term, domain event or edge. UI surface: none, unless the start-up warning also appears where Lighthouse lists recent problems; DESIGN confirms. |
| Improvement backlog | N/A, because it is asked only for new Epics. |
