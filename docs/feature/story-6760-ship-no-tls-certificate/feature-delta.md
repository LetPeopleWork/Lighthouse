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
- One CI job does use the shipped certificate: `ci_docker.yml` checks every new image through port 443. The maintainer
  was first told that nothing in CI uses it; DEVOPS below has the correction.
- A zip install opens only `http://localhost:5000`. HTTPS on 5001, which the documentation promises, opens only when
  the operator also sets an HTTPS address. Seen by running the application on 2026-12-24.
- The session cookie is HTTPS-only. Browsers make an exception for `localhost`.

### Maintainer decisions

| # | Decision | Status |
|---|---|---|
| M1 | Lighthouse only stops shipping the certificate. An install that still has the old file keeps its HTTPS and gets a start-up warning that the key is public. | Confirmed |
| M2 | Settings that name the old default path without a file there count as no certificate: HTTP only, and Lighthouse starts. | Confirmed |
| M3 | A configured own certificate that cannot be used stops the start. The log names the file and the reason. | Confirmed |
| M4 | The session cookie stays HTTPS-only. The documentation and the start-up log say that sign-in needs HTTPS. | Confirmed |
| M5 | CI gets no certificate and no HTTPS run. A backend test makes its own certificate. This replaces that sentence of the Story. | Confirmed |
| M7 | An own certificate is enough: when no address is configured, Lighthouse opens `https://localhost:5001` beside `http://localhost:5000`. Decided during DESIGN. | Confirmed |
| M8 | The chart keeps its 8443 line, so that older pinned images still start. This replaces that sentence of the Story; the listener itself is gone with the new image. Decided after DEVOPS. | Confirmed |
| M9 | CI checks the new image over HTTP only. This confirms M5 with the corrected fact. Decided after DEVOPS. | Confirmed |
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
| Zip install that never set an HTTPS address | Nothing; it never answered over HTTPS |
| Windows or Linux with an HTTPS address, updated from inside Lighthouse | Nothing breaks; a warning in the log and in the list of recent problems |
| Files replaced by hand, with an HTTPS address set | HTTP only, because the new settings name no certificate |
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

## DESIGN (2026-12-24)

The records are in `handoff.json`, readable as `architecture.md`; the lasting decision is
`docs/product/architecture/ADR-018.md`. Nothing is built. The facts come from ten starts of today's
application with different settings and from a small prototype of the switch.

### Answers to the questions of DISCUSS

| Question | Answer |
|---|---|
| Does a certificate in the web server's own settings count? | Yes. It works today and stays untouched, for each HTTPS address on its own. |
| How is the old certificate recognised? | File missing: by a path that ends in `certs/LighthouseCert.pfx`, so `/app/certs/...` counts too. File there: by its public key, so a renamed copy still warns and an own certificate under the old name does not. |
| Development without an ASP.NET dev certificate? | HTTP only, with the same log line. |
| Which host-starting tests cover this today? | None. `HostRunTest` starts an empty web server on a free port; the new tests follow it. Nothing is on `HostUsersStillToMove`. |

### How it works

One decision is taken before the web server binds. It removes the HTTPS addresses when there is no certificate, wherever
they were set, and leaves the HTTP addresses alone. If nothing has to be removed, the web server's settings are not touched.

| New or changed | Piece | Task |
|---|---|---|
| New | `Startup/HttpsPosture.cs` | The decision. Pure; knows no file, no certificate store and no web server. |
| New | `Startup/ConfiguredCertificate.cs` | Reads the file, words the refusal, knows the two published public keys. |
| Changed | `Program.ConfigureHttps` | Thin caller; writes the log line. |

The two published public keys are stored in the code as SHA-256 fingerprints. S1 calculates them from the certificate files
**before** it deletes those files: `LighthouseCert.pfx` and the SQLite example's `MyCustomCertificate.crt`.

### Behaviour that changes beside the request

- The old certificate never opens the new default address 5001. Otherwise an update would start HTTPS with a public key.
- A dev certificate on the machine is no longer used outside Development. Today it is, silently.
- An own certificate that cannot be used stops the start even when no HTTPS address is set.
- An own certificate without an address needs port 5001 to be free.

### Log lines (proposed wording)

| Level | Text |
|---|---|
| Information | HTTPS is off because no certificate is configured. Set Certificate:Path to turn it on, or put a reverse proxy with HTTPS in front of Lighthouse. |
| added with authentication on | Signing in from another machine needs HTTPS. |
| Warning | HTTPS uses the certificate that earlier versions of Lighthouse shipped. Its private key is public, so this connection is not protected. Replace it with your own certificate. |
| Fatal | The certificate {path} cannot be used: {reason}. Correct Certificate:Path and Certificate:Password, or remove both to run without HTTPS. |

"HTTPS is off" is not a Warning, because Lighthouse lists warnings to administrators as problems, and HTTP behind a
proxy is a normal set-up.

### Limits

- No formal model was run. The decision has a small, fixed set of cases, and the tests list all of them.
- The old certificate set through the web server's own settings gets no warning.
- While HTTPS is off, a changed address needs a restart.

## DEVOPS (2026-12-24)

### Correction: CI does use the shipped certificate

`ci_docker.yml` starts every new image and checks it through port 443. The job runs only on `main`, after the image is
pushed, and blocks the release. The commit that removes the certificate therefore also moves this check to port 80.
M5 was decided without this fact; the maintainer confirmed it afterwards as M9.

### Environments

| Environment | Effect | What to do |
|---|---|---|
| CI, image check | Goes red if left as it is | Port 80, in the same commit (S1) |
| CI, zip and auth runs | None, all HTTP | – |
| CI, chart install | None, because the chart keeps its 8443 setting | See below |
| Local `docker-*` scripts of the E2E project | They use the image's HTTPS port | HTTP port, in S1 |
| Users of `dev-latest` | The HTTPS port stops with the push to `main`, before any release | Announce with the push |
| Users of a released image | The HTTPS port stops with the update | Release note |

### Chart

The chart always installs the last released image, and its CI install test does too. If the 8443 line went now, that image
would fall back to its own address on port 443, which a non-root pod may not open, and the pod would crash in a loop. With the
new image the listener is gone even with the line in place. So the line stays (M8), with a comment that says why.

### Going back

An earlier image or zip starts as before and brings its own certificate. No data changes. An own certificate keeps working
in both directions.

### Health and logs

The health endpoints and the container health check use HTTP and do not change. No new metric or alert: the start-up line
says whether HTTPS is on, and the published key shows up in the list of recent problems.

### Documentation timing

The documentation goes live with the push, the released version follows later. The Certificate section says from which
version on Lighthouse ships no certificate.

### Usage data

N/A, because this removes something unsafe and adds no feature to count. Whether an instance runs HTTPS would describe its
security, and we do not collect that.

### Answered by the maintainer

M8 and M9 above. ADR-018 is accepted.

## DELIVER (2026-12-24)

### Maintainer decisions at the start

| # | Decision |
|---|---|
| M10 | The four log texts in the DESIGN section are used as proposed. Tests check them. |
| M11 | Rigor profile `thorough` for S1 and S2: `opus` builds, `sonnet` reviews and examines. |
| M12 | One push after S2, with all gates green. S1 is never pushed alone. |
| M13 | Each slice ends with refactoring and a review. Mutation testing runs once, at the end. |

No page, chart or dialog changes, so there is no UI sketch. The log texts are the only thing a user reads in the application.

Host-starting tests on this subject: none exists. The new tests follow `HostRunTest`, on free local ports.

### Settled while building

| Question | Answer |
|---|---|
| Does the web server's own certificate setting, with no address, open `https://localhost:5001` too? | No. Those settings stay with the web server, as today, and no "HTTPS is off" line is written. Taken while the maintainer was away, to be confirmed by them; one test in `HttpsAddressesTest` holds it. |
| HTTP/3 | Not tested by the start-up tests. |
| Why did 36 green tests miss a start that fails when `urls` names only HTTPS addresses? | The tests built an empty host and handed over the settings directly. The real host passes them on through one more layer, which treats an emptied value as not set. The tests now build the host the way the application does. |
| What if the old default path holds something that cannot be read, such as a folder that Docker made there? | It is refused like every other certificate that cannot be used. Only a path with nothing behind it counts as "no certificate". Decided while the maintainer was away. |
| Which paths count as the old default? | `LighthouseCert.pfx` directly in a folder whose whole name is `certs`, in upper or lower case. `mycerts/LighthouseCert.pfx` is an own certificate. Decided while the maintainer was away. |
| What does the log say when the published certificate is configured but no address uses HTTPS? | Nothing: neither the warning nor the line that no certificate is configured would be true. Decided while the maintainer was away. |
