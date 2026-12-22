# ADR-300: A stored tracker secret is used only for the address it was entered with

- **Status**: Accepted; built with Story #6926 (2026-12-22)
- **Feature**: epic-6349-shared-settings, Story #6926 (S4)
- **Follows**: maintainer decisions M28 (the backend enforces it), M19 (OAuth needs a new sign-in on an address change),
  M31, M41 and M68 (the texts), M65 and M66 (two accepted cases)

## Context

A connection keeps the secret somebody typed for it, or an OAuth sign-in, and uses it for every later save, check and
refresh. That secret was entered for one address. The page and every other caller need one rule for what happens to it
when the address changes. M28 puts the rule in the backend, so that it holds for every caller.

## Decision

1. **Another address needs the secret again.** A save or a check of an existing connection whose address (Jira Url,
   Azure DevOps Url, ServiceNow Instance Url; Linear and CSV have none) is not the stored one needs every secret of its
   sign-in method that is sent to the tracker. Without them it is refused with 400: nothing is saved and no call is
   made. The address is compared letter by letter after the normalization every save applies, so a cosmetic difference
   counts as a change.
2. **Only secrets that are sent to the tracker count.** An OAuth client secret goes to the identity provider and never
   to the tracker's address. It is not asked for again, and it is kept.
3. **A check at another address is handed over as a new connection**, with the id 0. It runs only with what was entered.
4. **An OAuth connection is signed out by such a save.** The save succeeds and removes the stored sign-in in the same
   unit of work; the connection fetches nothing until somebody signs in again. A check at another address is refused
   with `sign_in_required`, because there is no sign-in for that address yet.
5. **A save at another address drops the former secrets** that are sent to the tracker and were not entered again, and
   any former sign-in, whatever the sign-in method in use.
6. **A sign-in method key that the tracker does not know** keeps today's behaviour while the address stays. At another
   address the request is refused, and nothing stored goes out.
7. **Every other edit** saves and checks with the stored secret.
8. **One rule decides it.** `IConnectionCredentials.Judge` (Tracker integration, `Contracts`) answers with a
   `CredentialReentry`: address kept, entered again, secret missing, or sign-in needed. The connection save (Organisation
   set-up) and the connection check (Tracker integration) both ask it before anything is stored or sent.

The refusals name what to do. A save answers `secret-required-for-address-change` with "Enter the secret again to save
this connection." A check answers `secret_required` with, for example, "The address changed. Enter the API Token
again.", naming the field as the page shows it. The page asks for the field only while the address differs, and tells
the reader of an OAuth connection "Saving signs this connection out. Sign in again after saving."

## Alternatives

- **The secret on every save and check (M11).** Replaced by M28: an edit that keeps the address needs no secret.
- **The page alone asks.** Rejected by M28: the rule has to hold for every caller.
- **A host allowlist.** Later, under the security work, configured by the operator (M22).

## Checked

- `models/secret_on_url_change.qnt` (this Epic; Quint 0.33.1, simulator and Apalache, 6 steps): a stored secret or
  sign-in is only ever used at the address it was entered for. Each guard removed in a mutant produces a counterexample.
- `docs/feature/story-6926-secret-on-address-change/models/secret_on_address_change.qnt` models the Story as designed.
- Both were written before the build. The outcomes are pinned by the Story's tests of the save, the check and the
  sign-out.

## Consequences

- Positive: the same rule holds for the page, the API and every client.
- Negative: a client that changes an address without the secret gets 400; a cosmetic address difference that the
  normalization does not remove asks for the secret once more.
- Accepted: a backup whose connection was edited by hand is outside this rule; a later Story adds an integrity check for
  backups (M65). An OAuth sign-in started before an address change that completes after it counts as the new sign-in
  (M66).
