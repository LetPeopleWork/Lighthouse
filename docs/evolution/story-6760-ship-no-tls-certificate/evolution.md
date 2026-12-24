# Story 6760: ship no TLS certificate

Lighthouse shipped one certificate, `certs/LighthouseCert.pfx`, to everybody. Its private key was public, so HTTPS with it
protected nothing. Now Lighthouse ships none. It opens HTTPS only with a certificate that the operator configures, and
answers over HTTP otherwise.

Two slices, pushed together so that no version on `main` lacks the explanations:

| Slice | What it delivers | Commit |
|---|---|---|
| S1 | No certificate in the repository, image, packages or examples; HTTP only without one, HTTPS with an own one | `67d498757`, `b15512aa6` |
| S2 | A broken own certificate stops the start with a reason, the old certificate gives a warning, the documentation explains both | `46fbaea57`, `6c76c7716` |

The design and the reasons are in `docs/feature/story-6760-ship-no-tls-certificate/feature-delta.md` and in ADR-018 of
`docs/product/architecture/`.

## Maintainer decisions

| Decision | What shipped |
|---|---|
| M1: only stop shipping; an install that still has the old file keeps HTTPS and gets a warning | As decided |
| M2: the old default path without its file counts as no certificate | As decided |
| M3: an own certificate that cannot be used stops the start; the log names file and reason, never the password | As decided |
| M4: the session cookie stays HTTPS-only; documentation and log say that signing in needs HTTPS | As decided |
| M5, M9: no certificate and no HTTPS run in CI; CI checks the image over HTTP; tests make their own certificate | As decided |
| M7: an own certificate without an address opens `https://localhost:5001` beside `http://localhost:5000` | As decided |
| M8: the chart keeps its 8443 line, with a comment that says why | As decided |
| M10: the four log texts | Word for word |
| M11 to M13: `thorough`, one push after S2, refactoring and review per slice, mutation testing once | As decided |
| No usage-data event | None added |

Taken while the maintainer was away, **to be confirmed**:

- A certificate in the web server's own settings (`Kestrel:Certificates:Default`) without an address opens no HTTPS.
- Something unreadable at the old default path, such as a folder that Docker made, stops the start.
- Only `LighthouseCert.pfx` directly in a folder named `certs` counts as the old default.
- Nothing is logged when the old certificate is configured but no address uses HTTPS.

## How it was checked

- The review of the first slice found that Lighthouse did not start when only HTTPS addresses were configured and no
  certificate, although 36 tests were green: they built an emptied host. They now build it as the application does.
- The review of the second slice found that the old certificate could be served without its warning when
  `preferHostingUrls` is on. Fixed, with a test.
- The examination ran the real application, a package and the Docker image. It met 11 of 12 expectations. For the
  twelfth, nobody watched a real sign-in; the maintainer waived that on 2026-12-24. A test holds the `Secure` mark of the
  session cookie.
- `Scripts/examine/https-show.py` repeats all of these starts.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | All followed, see above. Four smaller ones wait for confirmation |
| Docs prose | Done: `docs/Installation/configuration.md`, `server.md`, `authentication.md`, `README.md`, `docs/compliance/cra-technical-file.md`, `cra-self-assessment.md` |
| Screenshots | N/A, because no page changed |
| Demo data | N/A, because it has nothing to do with certificates |
| Website assets | N/A, because no asset changed |
| Clients (CLI, MCP) | N/A, because no API changed. A client that calls the HTTPS address of a Docker install without an own certificate needs the HTTP address |
| Context map, `ARCHITECTURE.md` | ADR-270: N/A, because no context, term or event changed. `ARCHITECTURE.md`: the browser talks HTTP or HTTPS to Lighthouse |
| Usage-data event | N/A, by the maintainer's decision |
| Expensive tests in the area | None existed. The new tests start a bare web server, not the application |
| Mutation | 88.51 % on the backend code of this Story, see `mutation/results.md`. The three gaps worth a test are closed. The frontend did not change |
| Release notes | N/A; written at /release. It is a breaking change for Docker users of the HTTPS port and must say so |

## Left open

- When one of several HTTPS addresses has a certificate and another has none, the second is closed without a log line.
- An HTTPS endpoint with `Sni` where only some hosts have a certificate stops the start.
- A certificate named by `Kestrel:Certificates:Development` (Visual Studio's Docker profile) is not considered.
- Intermediate certificates inside a `.pfx` are not sent, as before.
- An HTTPS endpoint added to `appsettings.json` while Lighthouse runs opens a port that cannot answer until a restart.
- With the old certificate and no address, Lighthouse opens no HTTPS; the documentation does not mention that case.
- `examples/keycloak/realm-export.json` holds the token keys of the example realm and still allows `http://localhost:48332`.
- Nothing was run on Windows or macOS.
- No browser test was run before the push, because no page and no API changed. CI runs them all.
