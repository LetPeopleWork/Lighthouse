# Bug 6951: a limited key of an Emergency Admin had full rights

An API key that an Emergency Admin had limited, for example to one Team, still carried every right of its owner. The
emergency role was answered before the key's limits were looked at.

## What was delivered

The emergency role now counts as the owner's own rights, and a key's limits are applied to those as for any other owner.
A key without limits still carries all rights, and an Emergency Admin who signs in keeps full access. The docs say so in
`docs/settings/rbac.md`.

Workspace: `docs/feature/bug-6951-emergency-admin-key-limits/`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | Rigor `thorough`: followed. Push when gates, review and examination pass, without asking again: followed; the rebase before the push was asked for and approved. |
| Docs prose | `docs/settings/rbac.md`, the part on Emergency Admins. |
| Screenshots | N/A, no page changed. |
| Demo data | N/A, the bug is about access and shows nothing. |
| Website assets | N/A, no asset changed. |
| Clients (CLI, MCP) | N/A, no route and no answer changed its form. A limited key of an Emergency Admin is now refused outside its limits, also when a client uses it. |
| Context map, `ARCHITECTURE.md` | N/A, no concept, context or edge changed; the rule stays inside Access. |
| Usage-data event | N/A, a corrected right is nothing a person uses. |
| Expensive tests in the area | None touched. The new tests ask the service port and start no web host. |
| Mutation | Backend 86.18 % (`mutation/results.md`); frontend N/A, no production code changed. |
| Release notes | N/A; written at /release. |

## Knowingly left open

- Older comments in `RbacAdministrationServiceTest.cs` still point to decision records by number.
- 51 mutants in older lines of `RbacAdministrationService.cs` are not killed by the selected fast tests; the two
  refusals and the yes or no answers among them are worth tests of their own.
