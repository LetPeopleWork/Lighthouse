# Story 6926: a changed address needs the secret again

Epic 6349 Story S4. Workspace: `docs/feature/story-6926-secret-on-address-change/`. Decision record:
`docs/feature/epic-6349-shared-settings/design/adr-300-a-stored-tracker-secret-is-used-only-for-the-address-it-was-entered-with.md`.
Delivered 2026-12-22 in three slices through the nwdes route (rigor thorough: Opus builds, Sonnet reviews; M43).

## What shipped

- **S1:** a save or a check of a connection at another address needs the secret again. The backend decides it, for every
  caller. The answer names the field as the page shows it. Every other edit keeps the stored secret.
- **S2:** an OAuth connection is signed out when it is saved at another address, and needs a new sign-in.
- **S3:** the connection page asks for the secret only while the address differs, or says that saving signs the
  connection out. The link to Connection mapping stands below all options.
- **From the reviews:** a check at another address is handed over as a new connection. A sign-in method the tracker does
  not know is never enough at another address. A changed address that somebody else saved shows as a conflict.

**Commits:** `643ecdecf`, `21303dad6` (tests first); `7f491fdf1`, `50c017236`, `21b0c08b3`, `d48353cc8`, `d64d82c62`,
`2115ad1e0`, `2c620b227` (S1); `86b8e0e9f`, `44aa886cb`, `b4efb2803`, `65fb59c36`, `67a6c4046` (S2); `a225dd5be`,
`36279d5b7`, `9f7b91c21`, `bf316efa4`, `eb3e548ca`, `889349e13`, `3145ed070` (S3); `7db9b06a4` (mutation of S2);
`d67d35ade` (review); `1a799b955`, `fc5322c42` (examination).

## Gates

| Gate | Result |
|---|---|
| Tests | Full backend run: 19868 passed, 0 failed, 2 skipped (12 m 7 s). Full frontend run: 11248 tests in 864 files passed. Frontend build clean. Architecture tests: 3028 passed. No breaking change in the API document. |
| Mutation, backend | S1: 81.76 % (381 of 466). S2: 84.98 % (181 of 213). |
| Mutation, frontend | S3: 93.21 % (247 of 265). |
| EXAMINE | At `1a799b955`: E1 to E6 and E8 to E10 met, no waiver. E7 was dropped because a later decision (M68) replaced its text. |

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | M19, M28, M31, M41, M65, M66, M68, M69: followed, see `../epic-6349-shared-settings/evolution.md`. The page has one button, Save, which checks first, as before this Story; the "Validate" button of the sketch does not exist. |
| Docs prose | Done: `docs/settings/worktrackingsystems.md` (`5ce0823a5` and the joint pass). |
| Screenshots | Done in `8114ac9f8`: the connection pictures under `docs/assets/concepts/`. |
| Demo data | N/A, because demo connections read files and have no address. |
| Website assets | `docs/assets` pictures changed in `8114ac9f8`; the check of the website belongs to the release. |
| Clients (CLI, MCP) | N/A, because the clients are not a constraint (M53). A client that changes an address without the secret gets 400 with a text it can show. |
| Context map, `ARCHITECTURE.md` | Updated in this finalize: glossary row "Address of a connection", the edge from Organisation set-up to `IConnectionCredentials`. ADR-300 says what was built. |
| Usage-data event | N/A (DV13), because the refusal is a safeguard, not a use. |
| Expensive tests in the area | Three classes left `HostUsersStillToMove`: `ConnectionSecretStatePayloadTests`, `ConnectionValidationUnreadableSecretTests`, `WorkTrackingSystemConnectionConcurrencyTokenIntegrationTest`. The sign-in and ServiceNow connection classes and `WorkTrackingSystemConnectionRepositoryTest` stay, because their subject did not change and they are cheap. |
| Mutation | Gate met in every slice. `JiraWorkTrackingConnector.cs` was not mutated (7 changed lines in more than 3,000); two named test classes pin those lines. |
| E2E | Connection defaults, a unit on any level and the CSV connection: 6 of 6 passed on a throwaway instance, 2026-12-22. |
| Release notes | Drafted on this branch at the maintainer's request (`68f9e1172`). |

## Knowingly open

- An integrity check for backups is a later Story (M65).
- An OAuth sign-in that was already under way when the address changed counts as the new sign-in (M66, accepted).
- The page compares the address as it was typed; the backend compares it after its normalization. So the page can ask
  for the secret where the backend would not.
- A signed-out connection shows the same health text as one whose sign-in expired.
- A refusal on the connection page shows between the link and the Save button (accepted in the review).
