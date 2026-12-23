# Mutation testing: Bug 6951 (limited key of an Emergency Admin)

Run 2026-12-23 against `790551cc9`. The gate is an 80 % kill rate per stack the bug changed.

| Stack | Score | Counted | Killed | Survived | No coverage | Wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET 5.2.0), final run | **86.18 %** | 369 | 318 | 14 | 37 | 8 m 51 s |
| Backend, first run | 76.69 % | 369 | 283 | 16 | 70 | 4 m 56 s |
| Frontend | N/A, the fix changes no frontend production code | | | | | |

Config: `stryker.6951.backend.json`. The two runs differ only in the test selection. The first left out eight fast
classes that ask the same service through its port; the final one adds them. No test was written between the runs.

## Per file (final run)

| File | Killed | Survived | No coverage |
| --- | --- | --- | --- |
| `Modules/Access/Application/RbacAdministrationService.cs` | 303 | 14 | 37 |
| `Modules/Access/Domain/UserWithPermissions.cs` | 11 | 0 | 0 |
| `Models/Authorization/PermissionRule.cs` | 2 | 0 | 0 |
| `Models/Auth/AuthorizationConfiguration.cs` | 2 | 0 | 0 |

**The lines of this fix:** Stryker makes 2 mutants there, on the new Emergency Admin check in
`GetOwnerEffectiveAccessAsync`. Both are killed. That is too few to say much, so the stronger evidence is the oracle
going red on the unfixed service and when the check is broken by hand.

## Left alive, not closed in this bug

All 51 are in `RbacAdministrationService.cs`, on lines this fix does not change. They are listed by kind; they were not
examined one by one for equivalence. The closing review found none that lets a limited key keep more than its limits.

- **Texts of messages and log lines** (643, 648, 923, 932, 963, 995, 1004, 485, 488, 1192, 1194).
- **Order of listed group rules** (740).
- **Early exits** when a list is empty, the caller is unknown, RBAC is off, the premium gate is closed (100, 135, 175) or
  the caller is an administrator (105, 140, 180): 100 to 186, 1042, 1102 to 1181.
- **Two refusals:** removing the last System Admin (530) and a group rule that already exists (1009).
- **Yes or no answers no selected test reaches** (257, 331, 369, 378, 391, 407, 596).
- **Making the creator of a unit its Admin** (1361 to 1406).
- **Others:** the group claim name shown in the status (43), removing the permission rows of a deleted person (538), the
  filter for rules on all units (828).

The two refusals, the yes or no answers and the creator's rights are worth fast tests of their own, as a separate improvement. Host tests
were left out of the run, so some of these may be covered there; that was not checked.
