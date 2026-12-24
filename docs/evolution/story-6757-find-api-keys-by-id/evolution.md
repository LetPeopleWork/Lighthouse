# Story 6757: find API keys by their ID

A new API key carries an ID, so signing in takes one lookup and one fast hash, however many keys are stored. Before,
every request compared the key with every stored key, each time with a slow hash. An existing key keeps working and is
switched to the fast check on its first successful use. Until then its slow checks are limited to 10 per minute.

Three slices, each pushed on its own with green CI:

| Slice | What it delivers | Commit |
|---|---|---|
| S1 | New keys `lh_<id>_<secret>`, found by their ID; the Key column in the list | `2eee33060` |
| S2 | An existing key is checked fast after its first use, also when two first uses arrive at once | `a0e7ef832` |
| S3 | At most 10 slow checks in 60 seconds; beyond that "too many attempts" | `d36123d3b` |

The design, the model and the reasons are in `docs/feature/story-6757-find-api-keys-by-id/feature-delta.md`.

## Maintainer decisions

| Decision | What shipped |
|---|---|
| M1: a new key looks like `lh_<id>_<secret>`; the ID has 16 characters | As decided |
| M2: an old key is switched on its first successful use | As decided |
| M3: the list does not mark old keys; only the documentation explains them | As decided |
| M4: old keys have no end date; slow checks are limited, new and switched keys never | As decided: 10 in 60 seconds, all callers together, per server process |
| M5: a Key column after Name; an old key shows a dash | As decided, with the first 8 characters of the ID |
| The slow hash is kept for new keys, for going back to an earlier version | As decided |
| `RateLimits:Enabled=false` switches this limit off too, and the docs say so | As decided |
| The limit is set in the server configuration only, not on a page | As decided |
| No usage-data event | None added |

## How it was checked

- The examination on a real server and in a real browser met all 12 expectations. Signing in took about 4 ms with 2 and
  with 500 stored keys. The first use of an old key took about 170 ms, later ones about 5 ms.
- The first examination was indeterminate: its command ran out of time, and nothing showed the page in a browser. The
  command `api-keys-show` now does both.
- The two whole-feature review rounds found no fault in the product. The renewed review of the tests found one gap:
  nothing proved that a refused key leaves the stored one unchanged. It is tested now.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | All followed, see above |
| Docs prose | Done: `docs/settings/apikeys.md`, `docs/security.md`, `docs/aiintegration.md`, `docs/Installation/configuration.md`, and the CRA self-assessment |
| Screenshots | Done: `apikeys.png` retaken, now with a key in the list, so the Key column shows. `apikeys_create.png` was taken again and still matches |
| Demo data | N/A, because it holds no API keys |
| Website assets | N/A, because the website shows neither picture |
| Clients (CLI, MCP) | N/A, because a key is an opaque text to them and the list answer only gained a field |
| Context map, `ARCHITECTURE.md` | Done: key ID and key secret are in the glossary of ADR-270, and `ARCHITECTURE.md` describes the sign-in |
| Usage-data event | N/A, by the maintainer's decision |
| Expensive tests in the area | `McpInboundAuthIntegrationTest` moved to the service port and is gone. The others stay, each with its reason in `feature-delta.md` |
| Mutation | S1 91.13 % backend and 100 % frontend, S2 92.79 %, S3 83.73 %. No production code changed since S3 |
| Release notes | N/A; written at /release |

## Left open

- While the list of keys loads, and when it cannot be loaded, the page says "No API keys configured". It has done so
  since April 2026; this Story did not change it.
- A key that is deleted or changed during its own sign-in makes the request fail with an error instead of a refusal.
  This is older behaviour too.
- `ApiKeyService` has 8 constructor parameters. Creating keys and signing in with them could become two classes.
