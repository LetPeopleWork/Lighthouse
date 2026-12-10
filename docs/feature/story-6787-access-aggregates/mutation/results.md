# Mutation results: Story 6787

Run 2026-12-10 on frozen code, rebased onto `origin/main` `d7f0a8188`. Fast tests only (no web host, no container, no
live tracker). Config: `stryker.6787.backend.json`.

**On the changed lines: 90.4 %** (103 of 114 mutants killed).

| File | Killed | Of |
|---|---|---|
| `RbacAdministrationService.cs` (changed lines) | 30 | 38 |
| `RoleInScope.cs` (new) | 28 | 31 |
| `UserWithPermissions.cs` (new) | 14 | 14 |
| `ApiKeyWithPermissions.cs` (new) | 12 | 12 |
| `BootstrapPolicy.cs` (new) | 6 | 6 |
| `GroupRuleUniquenessPolicy.cs` (new) | 6 | 6 |
| `LastSystemAdminPolicy.cs` (new) | 3 | 3 |
| `ApiKeyController.cs`, `ApiKeyService.cs` (changed lines) | 4 | 4 |

Not killed by the fast tests:

- `RoleInScope.cs`: three mutants swap the order in which the kinds of scope are tried. The kinds exclude each other,
  so the order changes nothing that can be seen.
- `RbacAdministrationService.cs`: one drops the removal of a removed person's rows, which the database's cascade does
  as well. Seven are in the read after a group rule could not be stored because an equal one was stored meanwhile; that
  code only moved here.
