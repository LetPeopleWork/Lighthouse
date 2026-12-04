# Story 6755 — Configured emergency admins switch off self-bootstrap of the first System Admin

From a customer security review (2026-12-03). While no System Admin is stored in the database, the first
signed-in user can make themselves System Admin. Configuring `Authorization:EmergencySystemAdminSubjects`
does not stop this, because every check counts stored admins only.

## Waves

**Maintainer decision (2026-12-04):** skip DISCOVER, DIVERGE, DISCUSS and DESIGN (option A, in reply to
"skip DISCOVER, DIVERGE, DISCUSS and DESIGN, as for 6756 … with all three checks closed in this Story").
The Story states the outcome; one rule applied in three places, a small UI change, no new concept, no
event and no migration. Size S. Route: `/nw-deliver` (nwdes, no lane, main checkout).

**Scope decision (2026-12-04):** close all three places that count stored admins only, not only the
endpoint the Story names (see the design note).

### Context map (normally DISCUSS/DESIGN)

- Context touched: Access only (`Modules/Access/Application/RbacAdministrationService.cs`, and the Access
  settings page in the frontend). No new term: "Emergency Admin" and "bootstrap" are already in use. No new
  concept, no domain event.
- UI surface: **Access** (Settings → Access), already its target surface under ADR-271. Nothing moves.
- ADR-270 and `ARCHITECTURE.md` §4 are unchanged.

### Design note (normally DESIGN)

One rule: **bootstrap is open only while RBAC is enforced, no System Admin is stored, and no emergency admin
is configured.** The configured people are the admins from the start.

The rule lives in one private predicate of `RbacAdministrationService`, used by all three places that
today ask "is a System Admin stored?":

1. `BootstrapCurrentUserAsSystemAdminAsync`: refuses when bootstrap is not open. Reuses the existing
   `AlreadyBootstrapped` error code, so the controller keeps answering 409 and no contract changes.
2. `GetAuthorizationSummaryAsync`: the "every signed-in user is System Admin" branch runs only while
   bootstrap is open. Otherwise the normal path runs, where an emergency admin is System Admin through
   `CanManageRbacAsync` and everybody else gets their own effective access.
3. The `SystemAdminOrBootstrap` guard (licence import and clear): lets anyone through only while bootstrap
   is open. This reverses the rule documented in `docs/settings/rbac.md` ("the Emergency Admin does NOT
   count as a real System Admin" for the licence path); the docs change with it.

`RbacStatus`:
- `HasSystemAdmin` keeps its meaning (a System Admin is stored). No contract change for the clients.
- `ReadyForEnablement` becomes `premium gate && (stored admin || emergency admin configured)`, because the
  configured people are admins.

**AFK design decision (2026-12-04), found while authoring the S1 oracle:** the private enforcement gate
(`IsEnforcementGateSatisfiedAsync`, used by every Team/Portfolio read, write and create check) is
`premium && stored admin`, the same condition `ReadyForEnablement` shows. With the three changes above only,
an emergency admin on a fresh database could not bootstrap and could not read, write or create any Team or
Portfolio either, so "the configured people are the admins from the start" would not hold. The gate
therefore becomes `premium && (stored admin || emergency admin configured)`, the same rule as
`ReadyForEnablement`. Ordinary users gain nothing: they still get only their own effective access. With no
emergency admin configured, nothing changes. Recorded as a decision the maintainer may revisit.

Frontend: the bootstrap block on the Access page shows only when `!hasSystemAdmin &&
!hasEmergencyAdminConfigured` (both fields exist today). Copy: see the UI sketch decision below.

When none are configured, today's behaviour stays exactly as it is.

Lock-out check: RBAC enforcement is `Authorization:Enabled` only, so a mistyped emergency subject with no
stored admin leaves nobody able to administer or upload a licence. Recovery is the existing one (fix the
configured subject and restart), already documented under "Recover access when locked out".

## DEVOPS

- Platform risk: none. A rule in an application service plus one UI condition; no deployment, migration
  or CI change. The configuration key already exists.
- Usage-data event: **N/A**, because this closes a security hole on a one-time set-up path; it is not
  something a user chooses to use, and counting it would say nothing about adoption.

## Docs (finalize)

- `docs/settings/rbac.md`: the bootstrap section, the Emergency Admin section (remove the licence-path
  exception, recommend configuring emergency admins for server deployments such as Docker and
  Kubernetes), the "What each user sees" row for bootstrap mode.
- `docs/Installation/authentication.md` line 28: the bootstrap sentence.

## DELIVER

- Rigor profile: **`thorough`** for S1 and S2 (crafter and acceptance designer on `opus`, reviewers and
  examiner on `sonnet`), agreed with the maintainer on 2026-12-04, because the change comes from a customer
  security review.
- Push once, after S2, so the bootstrap button is never shown for an endpoint that refuses it.

**Maintainer decision (2026-12-04), UI sketch:** when emergency admins are configured and no System Admin
is stored, the bootstrap block is replaced by an info alert (existing MUI `Alert`, severity `info`, same
place under RBAC Status):

```
Settings → Access
▸ RBAC Status
ⓘ System Admins come from the server configuration (Emergency Admins).
  Grant System Admin to others below.
System Admins
[Search by name or email]  ...
```

With no emergency admin configured and no stored admin, the page is unchanged ("No System Admin is
assigned yet." and **Become First System Admin**). With a stored admin, neither block shows, as today. The
Access page loads with the existing status fetch, so it has no new loading or failure look.

| Slice | What it delivers |
|---|---|
| S1 | With emergency admins configured, nobody can make themselves the first System Admin, nobody is treated as System Admin just because none is stored, and licence upload is limited to admins; the status reports Ready. |
| S2 | The Access page offers no "Become First System Admin" button when emergency admins are configured, and says where the admins come from instead. |
| S3 | With emergency admins configured and none stored, the emergency admin can actually manage access on the Access page: the users table, SSO Groups and Everyone signed in sections load and show. |

**AFK finding (2026-12-04), added as S3:** preparing the auth E2E showed that the Access page loads users and
rules, and shows the SSO Groups and Everyone signed in sections, only when a System Admin is *stored*
(`RbacSettings.tsx` `load()` and two render gates). With self-bootstrap now refused, an emergency admin on a
fresh database would see the info line "Grant System Admin to others below" over an empty table, and nobody
could create the first stored System Admin through the UI. The backend endpoints already admit the emergency
admin. The page now treats "a System Admin is stored or an emergency admin is configured" as "an admin is in
place" for those gates; the info line keeps showing while none is stored. No new copy or control: the
approved sketch already promises this.
