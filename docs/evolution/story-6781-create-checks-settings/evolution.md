# Story 6781 — Creating a Team or Portfolio checks what editing it checks

Delivered 2026-12-11. ADO #6781, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6781-create-checks-settings/`.

## What was delivered

- **S1. Team create.** `TeamSettingsChecks` runs one sequence of checks for create and edit. A create now also refuses
  staleness thresholds out of range, invalid rule sets and invalid cycle times, in the edit's order and words.
- **S2. Portfolio create.** `PortfolioSettingsChecks` does the same: staleness thresholds and the blocked rule set.
- **S3. The person sees why.** The create wizard and the create form show a refusal in the error box they already
  have, in the server's words. Both swallowed it before. A refused edit stays as it was.

No migration. A stored Team or Portfolio that breaks a rule still loads; cloning it is now refused.

## What was learnt

- The baseline check stays in the controllers: the architecture rules list the types that may use the metrics code it
  needs, and that list must not grow.
- StrykerJS does not start on `main` since `cross-spawn` was pinned to 8.0.0 (see `mutation/results.md`).

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | N/A, because no page describes which checks a create runs. |
| Screenshots, website assets | N/A, because no screen changes until a create is refused, and the error box is the existing one. |
| Demo data | N/A, because no stored shape changed. |
| Clients (CLI, MCP) | N/A, because no route or body shape changed; a client that creates a unit gets the refusals an edit already gave it. |
| Context map, `ARCHITECTURE.md` | Done: ADR-291 says create and update check the same. No context, term or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: backend 97.4 %, frontend 93 % (`mutation/results.md`). |
| Release notes | N/A; written at /release (maintainer: none for this Story). |

## Knowingly left open

- A refused **edit** shows no words, as before (maintainer, 2026-12-10).

## Examination

EXAMINE did not pass: its three rounds ended without a verdict. The first two saw nothing because the host briefed the
examiner with a flag the probe refuses. The third saw every scenario pass (41 backend, 16 frontend), but test names
show no status codes or stored data. The host checked creates and edits in the running app instead: same status and
text, nothing stored, valid creates accepted. The error box was not opened in a browser. The maintainer approved the
push without a passed examination (2026-12-11).
