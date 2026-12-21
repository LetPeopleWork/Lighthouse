# ADR-300: A stored tracker secret is used only for the address it was entered with

- **Status**: Proposed (DESIGN, 2026-12-21, AFK propose mode)
- **Feature**: epic-6349-shared-settings, Story #6926 (S4)
- **Follows**: maintainer decisions M28 (the backend enforces it), M19 (OAuth needs a new sign-in on a URL change)

## Context

A customer security review (#6349, 2026-12-03) found that editing a connection's address reuses the stored secret: a save
or a validate with an empty secret field fills in the stored one (`PatchWorkTrackingSystemConnectionSecretsIfNeeded`,
`MergeOptions`) and sends it to the new host. M28 puts the rule in the backend, for every caller, UI or API.

## Decision

1. A save or validate of an existing connection whose **address** (Jira Url, Azure DevOps Url, ServiceNow Instance Url;
   none for Linear and CSV) differs from the stored address, after the normalization already applied on save, is refused
   with 400 unless every secret option of its authentication method is sent again. Nothing is saved and no call leaves
   the machine.
2. An OAuth connection saved with a changed address loses its stored grant in the same unit of work; it needs a new
   sign-in before anything is fetched. A validate with a changed address and no new grant is refused.
3. Every other edit saves and validates with the stored secret.
4. One pure rule decides it (`CredentialReentry`), asked first by the save and the validate routes.

## Alternatives

- **The secret on every save and validate (M11).** Replaced by M28: edits that do not change the address need no secret.
- **Only the UI asks.** Rejected by M28: an API caller would still leak the secret.
- **A host allowlist.** Later, under the security work, configured by the operator (M22).

## Checked

`models/secret_on_url_change.qnt` (Quint 0.33.1, simulator and Apalache, 6 steps): a stored secret or grant is only ever
sent to the address it was entered for, with stale versions, old clients, validate and OAuth. Each guard removed in a
mutant produces a counterexample. Not checked: address normalization edge cases (treated as changes).

## Consequences

- Positive: the reported path is closed for every caller.
- Negative: an old client that changes an address without the secret gets 400; a cosmetic address difference that the
  normalization does not remove asks for the secret once more.
