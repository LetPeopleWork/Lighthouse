# Story 6870 C — Access keeps its embed tokens and its start-up setting

Feature C of three for ADO #6870 (A, B, C). Workspace: `docs/feature/story-6870-c-access-tokens-and-start/`; decisions and design:
`docs/feature/story-6870-owner-writes-outside-modules/feature-delta.md`.

## What was delivered

Backend only, behaviour-free, with no migration. The list of writers that sit in no module went from 6 lines to 4, and those four
stay on purpose. This completes the Story: the list started at 30.

- The embed session token repository and its port moved into Access.
- The seeder that stores the "everyone signed in" setting moved into Access. It still runs at the same point of the start.

## What was learnt

- Three rules on embed tokens had no test that noticed when they broke: a sign-in outcome is collected once, its secret and its
  expiry are written together, and clearing old tokens leaves a collected but unredeemed one alone. Breaking the code on purpose
  before the move showed that. All three are pinned now.
- The race test for the collection of a sign-in outcome stayed green with the once-only condition removed. It does not guard that
  rule on its own.
- An acceptance record names the path of each test. When a test file moves with its class, the record has to follow.
- A commit that only rewrites comments in code files is a `refactor`, not `docs`. The final review rejects the wrong type.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M1 to M5: settled with feature A, and M3's seeder had already moved. M6: done in feature B. M7: the four lines stay, each with a comment that says why. M8: this push. |
| Docs prose, screenshots, website assets | N/A, because nothing a user sees changed. |
| Demo data | N/A, because no demo data uses embed tokens or the setting. |
| Clients (CLI, MCP) | N/A, because no route, status or text changed. |
| Context map, `ARCHITECTURE.md` | Updated: Access has 34 listed edges, one less than before. No context and no term changed. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Expensive tests in the area | `EmbedSessionTokenRepositoryTest` moved off the web host. `ViewerEmbedSessionJourneyTests` (a journey) and `EmbedSessionSingleUseConcurrencyTests` (a race on a real database) stay. |
| Mutation | Backend 81.25 % on the two moved classes (26 of 32). Frontend N/A, because no frontend file changed. |
| Final review | Accepted on the second look. The first rejected the type of one commit. |
| EXAMINE | Accepted: all five expectations met, nothing waived. |
| Full backend tests | 20,003 passed, 2 skipped, 0 failed. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- The unit tests of `EmbedSessionTokenService` leave much of redeeming and collecting to the journey and race tests, which start a
  host. Testing those paths at the service would be a small improvement item.
- `Program.cs` still has comments that cite document numbers. This feature rewrote only what stood beside its own lines.
