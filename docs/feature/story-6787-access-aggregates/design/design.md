# Story 6787, S08-F6: Access aggregates, role in scope and System Admin policies

Read at HEAD 7ba9f1b22 (2026-12-10). Nothing was run; the races below are read from the code, not reproduced, and no model checker was run.

## 1. What it changes

The Access rules get a home of their own: which role fits which scope, who may be the last System Admin, when the first one may be claimed, when a group rule is a duplicate, and what a user's or a key's rows allow. Each is a small type without a database, tested alone.
`IRbacAdministrationService`, every route, status, message, table and column stay. So does reading access (`EffectiveAccess`), and the existing RBAC tests are not edited.

**The question the story asks first: there is no guard today.** Two "remove System Admin" requests at the same time can both succeed and leave none. And one request is enough: removing the *user* never checks at all. See M1.

## 2. Facts

`Rbac` = `Modules/Access/Application/RbacAdministrationService.cs`.

### The last System Admin: what protects it today

| Path | Check | What can go wrong |
|---|---|---|
| Remove the role, `Rbac:538-567` | Reads the number of System Admin rows, refuses at 1 | Two requests for two different admins both read 2, both delete. `UserPermission` has no concurrency token, and nothing else is claimed. |
| Remove the user, `Rbac:569-594`, `AuthorizationController:137-161` | **None** | The only stored System Admin can be deleted. The page hides **Remove** on your own row only (`RbacSettings.tsx:416`), so on the page it takes someone who is System Admin through an SSO group; through the API, the admin's own call is enough. |
| Claim the first role, `Rbac:479-499` | Open while none is stored and no emergency admin is configured (`Rbac:1414-1423`) | Two claims at once both win. Harmless compared with the above. |

Why it matters: with none left and no emergency admin configured, everyone who can sign in is offered System Admin (`Rbac:437`), and the first to claim it keeps it. An SSO group that gives System Admin does not count as "one is stored". `DeleteUserAsync_ExistingUserWithMultiplePermissions` (`RbacAdministrationServiceTest.cs:1373`) even carries a comment saying that deleting a user "is not blocked by last-admin invariants downstream" only because another admin exists. No such rule exists.

A side effect of the same gap: the unique index on permissions does not stop two System Admin rows for one person (an empty scope counts as distinct), and then removing the role answers 500 (`SingleOrDefault`, `Rbac:541`).

### Where each rule lives

| Rule | Where | Answer | Pinned by | No test for |
|---|---|---|---|---|
| Team member: Team Admin or Viewer | `Rbac:725`; unknown word `AuthorizationController:197` | 400 "Role is invalid for team scope." | `RbacAdministrationServiceTest:822` (code); `AdminOnAllSystemOnlyRefusalsTest:72` (Admin on all) | The text at the port; each refused role |
| Portfolio member: Portfolio Admin or Viewer | `Rbac:771`; `AuthorizationController:276` | 400 "Role is invalid for portfolio scope." | `:2104` (code) | The same |
| Group rule: role fits scope | `Rbac:1093, 1157, 1360-1375` | 400 "Role is invalid for the provided scope." | `ViewerOnAllAtThePortTest:253`: every role × scope × unit. Strong | The text; the refusal when *changing* a role (`:1157`) |
| Group value required | `Rbac:1085` | 400 "Group value is required." | `:2310` (code) | The text |
| Duplicate group rule | `Rbac:1100, 1164` | 400 "This group already has this role here." | `:2369, 3145, 3181`; `ViewerOnAllAtThePortTest:157, 172, 193` | – |
| API key scope entry | `API/ApiKeyController.cs:52-58, 91-102` | 400 "API key scope entry is invalid." | `ApiKeyControllerTest:143, 171`; Admin on all at `AdminOnAllSystemOnlyRefusalsTest:72` | **Viewer on all units** (refused today); System Admin with a unit number (accepted today) |
| API key name required | `ApiKeyController.cs:33` | 400 "API key name is required." | `ApiKeyControllerTest:67`; `ApiKeyControllerHttpSmokeTests:129` | The text |
| A key with no rows carries its owner's full access | `Rbac:1205-1213`; `ApiKeyService:68`; delete the key with its last row `Rbac:922` | – | `RbacAdministrationServiceTest:3592-3616, 3685, 3747-3793`; `ApiKeyServiceCreatesAllOrNothingTest` | – |
| Only a unit's rows can be removed with the unit | `Rbac:855` | `NotAUnitScope`, logged by the handler | `:3707` | – |
| Bootstrap only while none exists | `Rbac:481` | 409 "A System Admin already exists." | `EmergencyAdminsCloseBootstrapTest`, `:59` | Refusal because one is *stored*; the text at the port |
| Never remove the last | `Rbac:557` | 400 "Cannot remove the last System Admin." | `:97` (code), `:1927` | The text at the port; a user with several rows |

### Where the copies differ

- **All units.** The group rule accepts Viewer and Admin on all units; members and keys must refuse both. One shared check used carelessly would let a key be issued on all units. **This is the story's main trap**, and the Viewer half has no test.
- **System Admin with a unit number.** Group rule: refused. Key: accepted, stored, and grants nothing, because reading ignores it (`EffectiveAccess.cs:46`). Cleaning the number away would turn that dead key into a System Admin key.
- **Order in the key check.** Entries are judged one by one, so "not yours to give" (403) on entry 1 wins over "invalid" (400) on entry 2.
- **The store's word on duplicates.** The index catches two equal rules only for one unit, and the loser gets a 500. For System and all-units rules it does not; removing one removes its twins (`Rbac:1130`). Kept.

## 3. Design

All new types in `Modules.Access.Domain`: no database, no other context. They use only Models types, as the Access Domain rule demands.

| Type | Owns | Used by |
|---|---|---|
| `RoleInScope` (value object, built only valid) | One table: System Admin on the organisation; Viewer or Admin on all on every unit; the unit's admin role or Viewer on one unit. The unit is a `UnitId`, and the admin role comes from its place (leaf or above), so Epic 6455 changes one line | Group rules, members, key entries, unit removal |
| `LastSystemAdminPolicy` | The last one stays. Counts persons, not rows | Remove role (and remove user, after M1) |
| `BootstrapPolicy` | The first may be claimed only while none is stored or configured | Claim, summary, the "or bootstrap" check |
| `GroupRuleUniquenessPolicy` | Same group, role and scope only once; saving a rule with its own role is fine | Create and change a group rule |
| `UserWithPermissions` (aggregate) | One user and their rows: give or take System Admin, set the one role on a unit, leave a unit. Answers which rows to add and remove | The write methods of `Rbac` |
| `ApiKeyWithPermissions` (aggregate) | One key and its rows: needs a name; no rows means the owner's full access, some rows mean exactly those; a limited key never becomes a full one | `ApiKeyService`, the reading of a key's limit |

**All-units is a third scope.** The maintainer's decision named "organisation-wide or a unit id"; the code has had "all units" since system-wide access shipped. `RoleInScope` carries all three, and each caller says which it takes: members one unit, keys the organisation or one unit, group rules all three.

**How a refusal comes back.** A policy or aggregate returns the same `RbacOperationResult` as today, code and text included; controllers are untouched except the key controller, which asks `RoleInScope` instead of its own table and keeps its order and texts. `IApiKeyService` keeps its signature. A name check stays the controller's first step, asking the aggregate's rule.

**Rows that already break a rule** still load, list, grant nothing and can be removed, because reading and listing stay on the raw rows. `RoleInScope` is built only when something is written.

**Two behaviours kept on purpose, each pinned by a new test first:** a key entry for System Admin with a unit number is still accepted and stored as sent; Viewer on all units is still refused for a key.

**One visible difference, safe:** a person with two System Admin rows can be demoted (204 or the last-admin refusal) instead of getting a 500.

### EF

No mapping change. The two aggregates are built from the loaded row and its permission rows; they are not EF entities and add no navigation. So no migration, no model snapshot change.

| Choice | Chosen | Rejected, and why |
|---|---|---|
| How a user holds its permissions | An aggregate built with its rows; it cannot exist without them | An EF collection on `UserProfile` / `ApiKey`. Forget to load it and a *limited key reads as a full one*, silently. It would also bypass the rule that only `Rbac` reads the permission table |
| Reading access | Unchanged | Moving it into the aggregate: most risk, no rule gained |
| Removing a deleted unit's rows | Stays one set-based transaction with its claim per key | Loading every user and key: slower, and loses the tested race guard |
| Splitting `Rbac` into several services | Not here | Its interface is pinned member by member and every controller uses it |
| Who decides on rules across users | Named policies | A "System Administrators" aggregate: refused in ADR-291 |

`AppliesTo` (all-units part, shared with the wire) stays where it is; `RoleInScope` asks it.

## 4. Slices

All **thorough**. Existing RBAC tests unmodified in each. The order is fixed.

| Slice | What | Files | Oracle |
|---|---|---|---|
| 1. Role in scope | `RoleInScope` answers every "does this role fit" question; the four copies go | ~5 production, ~4 test | Table over every role × scope × number, per caller, with literal expected answers. **RED:** the type is on the Access list and does not exist; `RbacAdministrationService` and `ApiKeyController` still decide themselves (IL check). **Green before and after:** Viewer on all units refused for a key and for a member; the numbered System Admin key; 403 before 400; all texts |
| 2. Policies | `LastSystemAdminPolicy`, `BootstrapPolicy`, `GroupRuleUniquenessPolicy` | ~5 production, ~5 test | Each policy alone: 0, 1, 2 admins; emergency admin yes or no; equal, twin, own-role rule. **RED:** types missing; two rows for one person answer 500. At the port: the exact texts |
| 3. Aggregates | `UserWithPermissions`, `ApiKeyWithPermissions` | ~5 production, ~5 test | Which rows come and go for grant, demote, change, leave, unnamed key. **RED:** types missing. Must fail if a limited key can end with no rows |

Mutation run per slice on the new types, as for other multi-slice features. If M1 is accepted, that bug ships before slice 1; slice 2 then only names its check.

## 5. Shared files

Edited by this story:

- `Architecture/AccessAndLicensingMembership.cs`: the Access Domain list (all slices). The only ratchet list certain to change.
- `Architecture/AccessModuleBoundariesArchUnitTest.cs`: the EF edge list, only if an edge disappears (it may only shrink).
- `docs/product/architecture/adr-270-...md` (R-A1 count, the rows "Role in scope" and "Last System Admin"), `adr-291-...md` (Access rows 23-26, 28-29 and the all-units correction), `ARCHITECTURE.md`.
- Production: `RbacAdministrationService.cs`, `ApiKeyController.cs`, `ApiKeyService.cs`.

Not touched: `LighthouseAppContext.cs`, migrations, `AccessModule.cs` (policies need no registration), `TableOwnership.cs`, `KernelCatalogue.cs`, `AccessTablesSingleReaderArchUnitTest.cs`, `HostUsersStillToMove`.

**With S10 (6384):** S10 C touches none of the three production files. S10 B3 is editing tests beside them now (`EmergencyAdminsCloseBootstrapTest`, `AdminOnAllAtThePortTest`, `SystemWideAccessScenario`, `S16_…`); this story adds new test files and edits none of those. Shared documents only: ADR-291 and `ARCHITECTURE.md`. Can run in parallel with the other follow-ups; no other one edits the Access list.

## 6. UI

None. Same screens, API, CLI and MCP, same statuses and texts. (M1, if accepted, is the one visible change; described there.)

## 7. For the maintainer

**M1. The last System Admin can be removed today. Fix it first, as its own bug?** (Visible.)

| Where | Today | After |
|---|---|---|
| **Remove** on the only stored System Admin (Settings → Access → Users, by someone who is System Admin through an SSO group; or a direct API call, also on oneself) | User is gone, no System Admin is stored, and without an emergency admin any signed-in person can claim it | Refused: 400 "Cannot remove the last System Admin."; the page shows its existing "Failed to remove user." |
| Two admins demote or remove each other at the same second | Both succeed, none is left | The second gets 409, the existing "changed by someone else" answer; the page shows its existing error |

| Option | Consequence |
|---|---|
| **a. Own bug, before slice 1 (recommended)** | About 5 files, no migration. The story itself stays free of behaviour changes. It only ever refuses more |
| b. Inside slice 2 | One delivery, but the story then changes behaviour |
| c. Leave it | The policy would name a rule the product does not keep |

How it would work: both paths ask `LastSystemAdminPolicy` (which the bug then introduces), and both write a new token on every System Admin's user row. That row already has a concurrency token, so the slower request is refused by the store on SQLite and Postgres. No schema change, and the existing tests' in-memory database supports it. Cost: an admin who saves something in that same instant may also get the 409 and has to save again.
Should an emergency admin in the configuration lift the refusal? Recommended no: removing the role refuses regardless today.

No other question.

## 8. Checklist

- **RBAC:** this is RBAC code; no right is added, removed or widened.
- **Clients (CLI/MCP):** N/A, because no route, shape or answer changes (M1 reuses a 400 and the standard 409).
- **Website:** N/A, because nothing is visible.
- **Docs:** N/A for users; with M1, one sentence in `docs/settings/rbac.md`.
- **Demo data:** N/A, because no data changes.
- **Usage-data event:** N/A, because no new use to count.
- **Context map:** no new context or edge; two glossary rows lose their "target" mark.

## Maintainer decisions (2026-12-10)
- M1: no Bug. Inside this Story, removing a USER asks the same last-System-Admin rule ("Cannot remove the last System Admin."). The simultaneous case is ignored: no token on the admins' rows.
- UI: the access page keeps its fixed text "Failed to remove user."; no frontend change.
- Rigor: thorough.
