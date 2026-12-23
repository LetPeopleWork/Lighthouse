# Bug 6955: a limited key listed and deleted all of its owner's keys

A script signed in with a limited API key could list every key of the key's owner and delete each of them, also the ones
with more rights than its own.

## What was delivered

A limited key lists and deletes only keys within its own rights, the same rule as for creating one. Any other key of the
owner answers as one that does not exist. The owner's own sign-in and a key without limits still handle all keys. One
class, `CallerApiKeyRights`, now answers this question for create, list and delete. A create request with an empty entry
in its list of scopes is refused as invalid instead of ending in a server error.

Workspace: `docs/feature/bug-6955-limited-key-lists-and-deletes/`.

## Finalize checklist

| Item | Answer |
|---|---|
| Maintainer decisions | List and delete only within the key's own rights: followed. Rigor `thorough`: followed. Push when green: followed. |
| Docs prose | `docs/settings/apikeys.md`. |
| Screenshots | N/A, no page changed. |
| Demo data | N/A, the bug is about access and shows nothing. |
| Website assets | N/A, no asset changed. |
| Clients (CLI, MCP) | N/A, no route and no answer changed its form. A client that uses a limited key sees fewer keys. |
| Context map, `ARCHITECTURE.md` | N/A, no context or edge changed; the new class is an application service inside Access. |
| Usage-data event | N/A, a corrected right is nothing a person uses. |
| Expensive tests in the area | None touched. The new tests ask the service port and start no web host. |
| Mutation | Backend 89.53 % (`mutation/results.md`); frontend N/A, no file changed. |
| Release notes | N/A; written at /release. |

## Choices made while building, for the maintainer to know

- A key without limits is never within the rights of a limited key.
- The rule also holds when role-based access is off.

## Knowingly left open

- A limited key whose owner has lost the rights it names cannot delete itself.
- With role-based access on and no premium license, a key limited to a unit lists no keys.
