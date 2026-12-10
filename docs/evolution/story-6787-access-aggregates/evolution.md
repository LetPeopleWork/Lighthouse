# Story 6787 S08-F6 — The access rules have one home each

Delivered 2026-12-10. ADO #6787, a follow-up of S08 (aggregates and invariants). Workspace:
`docs/feature/story-6787-access-aggregates/`.

## What was delivered

Backend only, with no migration. The rules live in Access' `Domain` layer, in types that need no database.

- **S1. Which role fits which scope: `RoleInScope`.** It answers for a Team member, a Portfolio member, a group rule
  and an API key entry. Four copies of the rule are gone.
- **S2. Three policies.** `LastSystemAdminPolicy`, `BootstrapPolicy` (the first System Admin) and
  `GroupRuleUniquenessPolicy`.
- **S3. What a person's and a key's rows allow: `UserWithPermissions` and `ApiKeyWithPermissions`.** Setting and
  leaving a role were four near-copies, and three places each decided that a key without limits has its owner's access.

Two things a user can see:

- Removing the last System Admin as a user is refused, as taking the role away already was.
- Somebody who holds the System Admin role twice can be demoted; before, that failed.

## What was learnt

- Most of the behaviour was held well by existing tests. The gain of S3 is less duplication; its one safety gain is
  that "no rows means full access" is decided in a single place.
- The newer analyzer on `main` broke the build only after the rebase. Rebase before the whole-Story review, not after.

## Finalize checklist

| Item | Answer |
|---|---|
| Docs prose | Done: `docs/settings/rbac.md` says that the last System Admin can neither lose the role nor be removed. |
| Screenshots | N/A, because no screen changed. The access page keeps its text (maintainer, 2026-12-10). |
| Demo data | N/A, because no stored shape changed. |
| Website assets | N/A, because no asset under `docs/assets/` changed. |
| Clients (CLI, MCP) | N/A, because the clients manage no users, and no route or response shape changed. |
| Context map, `ARCHITECTURE.md` | Done: ADR-270, ADR-291 and `ARCHITECTURE.md` name the new types. No context or edge was added. |
| Usage-data event | N/A, because the Story adds no user action to count. |
| Mutation | Done: 90.4 % on the changed lines, each survivor explained (`mutation/results.md`). |
| Release notes | N/A; written at /release. |

## Knowingly left open

- Two requests at the same time are not guarded against each other (maintainer, 2026-12-10).
- EXAMINE accepted the Story. E8 (existing tests unmodified) and E10 (stored rows that break a rule) carry
  observation-gap waivers: no examiner probe can show a diff or seed such rows.
