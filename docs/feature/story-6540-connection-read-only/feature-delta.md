# Story #6540: Reading one connection no longer writes

Improvement item under Epic #6508 (Thin services and controllers). Its catalogue and rules live in
`docs/feature/epic-6264-modular-monolith/` (see "How to pick up a Story"). It runs before Epic #6349 (decision M12 in
`docs/feature/epic-6349-shared-settings/feature-delta.md`). Found under Bug #6534
(`docs/feature/bug-6534-action-access-markers/feature-delta.md`), which put the GET behind a System Admin guard and left the write in place.

Route: nwdes host-led, one lane (`lanes/story-6540-connection-read-only`), profile `standard`
(architect, acceptance designer, crafter on sonnet; reviewers and examiner on haiku).

## Wave: DISCUSS / [REF] Scope

DISCUSS: covered by the ADO description and M12 of Epic 6349; waves start at DESIGN.

`GET api/latest/worktrackingsystemconnections/{id}` also registers the connector's predefined additional fields on the
connection and saves them (`EnsurePredefinedAdditionalFieldsRegistered` in `WorkTrackingSystemConnectionController`),
so a read changes stored data. The write moves to where a connection is saved or refreshed. The GET only reads.
Behaviour-free for callers: the fields a System Admin sees stay the same.

### Baseline re-count (at pick-up, 2026-12-21)

| Measure | Value |
|---|---|
| Writers of predefined fields | 2: the controller GET (persists), the Jira connector sync path (in memory only) |
| Controller write sites on the GET path | 1 (`connectionStore.Update` + `SaveChanges` inside `EnsurePredefinedAdditionalFieldsRegistered`) |
| Production callers of `GetPredefinedAdditionalFields` | 2 (controller, Jira connector); ADO, Linear, CSV, ServiceNow return none |
| Host-starting test classes in the area, on `HostUsersStillToMove` | `Slice05PredefinedFieldTest` (plus the connection acceptance classes listed there) |
| `HostUsersStillToMove` entries (whole list) | 278 |

## Wave: DISCUSS / [REF] Improvement checklist

- [x] Ratchet in the same change: a rule that fails when a GET action on a connection writes (design decides the form)
- [x] Behaviour-free: routes, DTO shapes and served fields unchanged; existing API tests green unmodified except those that move with the code
- [ ] Mutation score in the touched area does not drop (root runs it last, on frozen code)
- [x] Moves separate from edits
- [x] ARCHITECTURE.md updated in the same change where a decision changes
- [x] Terminology: no tracker-specific words in docs
- [x] Cross-cutting re-check: RBAC (GET guard unchanged), Lighthouse-Clients (no API change), Website (none), usage-data event, UI sketch (no UI)
- [ ] Touched host tests moved down a layer where possible; lines come off `HostUsersStillToMove`

## Wave: DEVOPS

Usage data: N/A, behaviour-free. No platform risk: no new infrastructure, configuration or migration of schema.

## Maintainer decisions

- Rigor profile `standard` proposed to the maintainer for this AFK run (sonnet roles, haiku reviewers).

## Wave: DESIGN / [REF] Decision

The write leaves the GET and moves to the connection itself: `WorkTrackingSystemConnection.RegisterPredefinedFields`
(one dedup key: predefined flag plus display name; adds a missing row, corrects a drifted Reference in place, never
duplicates) and `AdditionalFieldsAsServed` (a pure projection of detached copies). The GET builds its response from the
projection, with the connector-resolved Reference and the stored id, and calls no store member. Registration runs where
a connection is created (POST), saved (`ConnectionSaveService.Commit`) and at start (a seeder for rows that already
exist). The Jira sync's in-memory twin is replaced by the same entity method. A missing row is never served as a field
with id 0, because rules, defaults and write-back key on field ids. The only visible difference: the concurrency token no
longer moves on the first read. Ratchet: an architecture rule that no GET action on the connection reaches a store
write. Model: `model/connection_read_only.qnt`. Full record: `brief.md`, `architecture.md`.

Examiner probe: `backend-tests` with fragments `ConnectionReadIsReadOnly`, `PredefinedAdditionalFields`, `Slice05PredefinedField`; `architecture-rules ConnectionReadsWriteNothing`.

## Delivery notes (for the maintainer)

- Decision to confirm: the boundary rule between modules forbids OrganisationSetup from reaching the connector factory, so the save service reaches the connector's predefined fields through a new published port `IPredefinedAdditionalFields` (TrackerIntegration contracts), and the start-up seeder lives in TrackerIntegration (the acceptance harnesses compose no TrackerIntegration). Rule-forced, recorded in the design; the AFK run proceeded on it. Say so if you want another shape.
- Tests that pinned the removed behaviour moved with it: wire row S2 of `ConnectionReadWireContractTest` (GET no longer reconciles by writing; it serves the reconciled field) and one scenario of `Slice01SavesThatStartNothingScenarios` (deleted).
- Mutation: left to the root, last, on frozen code.
- Checklist cross-cutting answers: RBAC unchanged (GET guard stays), Lighthouse-Clients none (no API change), Website none, usage data N/A, UI sketch none.
- `HostUsersStillToMove` unchanged: `Slice05PredefinedFieldTest` still starts a host for wire rows that only a host proves (other trackers, PUT, inbound-only, slot count). One redundant host row was deleted.
