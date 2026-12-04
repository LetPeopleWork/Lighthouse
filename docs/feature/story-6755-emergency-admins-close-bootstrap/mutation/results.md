# Mutation testing — 6755 (configured emergency admins switch off self-bootstrap)

Run 2026-12-04 against `83cab340d` (rebased onto `main` @ `bdfb9571f`). Gate is 80 % kill rate on each stack touched.

| stack | scope | score | killed | survived | no coverage | wall clock |
| --- | --- | --- | --- | --- | --- | --- |
| Backend (Stryker.NET) | Changed lines | **11 of 11 killed** | 11 | 0 | 0 | |
| Backend (Stryker.NET) | Whole files | 69.19 % | 366 | 40 | 123 | 6 m 41 s |
| Frontend (StrykerJS) | Changed lines | **96.43 %** | 27 | 1 | 0 | 43 s |

Configs: `stryker.6755.backend.json`, `stryker.6755.frontend.json`, `vitest.stryker.6755.ts` (copy it into
`Lighthouse.Frontend/` for the run; the frontend config names it relative to that folder).

## Backend

Stryker.NET mutates whole files, and `RbacAdministrationService.cs` has about 1,570 lines, of which this Story changed
about 20. The whole-file figure mostly scores older code whose acceptance and integration suites are left out of the
filter (an earlier Story on the same file recorded 68.15 %). It says little about this change; the changed-line table
does.

| File | killed | survived | no coverage | score |
| --- | --- | --- | --- | --- |
| `Models/Auth/AuthorizationConfiguration.cs` | 1 | 0 | 0 | 100 % |
| `Modules/Access/Application/RbacAdministrationService.cs` | 351 | 37 | 123 | 68.69 % |
| `Startup/AuthPostureBanner.cs` | 14 | 3 | 0 | 82.35 % |

### Changed lines

| Line | Code | Mutation | Result |
| --- | --- | --- | --- |
| `AuthorizationConfiguration` 9 | `EmergencySystemAdminSubjects.Count > 0` | `>= 0` | Killed |
| `RbacAdministrationService` 367–369 | `!IsRbacEnforced \|\| IsBootstrapOpen \|\| CanManageRbac` (licence guard) | both `\|\|` to `&&`, remove the `!` | 3 Killed |
| `RbacAdministrationService` 437 | `if (await IsBootstrapOpenAsync(...))` (summary) | negate | Killed |
| `RbacAdministrationService` 481 | `if (!await IsBootstrapOpenAsync(...))` (bootstrap) | remove the `!` | Killed |
| `RbacAdministrationService` 1416 | `HasEmergencyAdmins \|\| HasSystemAdminAsync` | `&&` | Killed |
| `RbacAdministrationService` 1422 | `!await HasAdminInPlaceAsync(...)` | remove the `!` | Killed |
| `AuthPostureBanner` 24 | `Enabled && HasEmergencyAdmins` | `\|\|`, negate | 2 Killed |

Two further mutants on line 9 of `AuthorizationConfiguration` (`< 0`, `Count` to `Sum`) did not compile. The changed lines
34, 43–44 and 1463 of `RbacAdministrationService` (assignments and the return of an awaited call) produce no mutant.

Test filter: `RbacAdministrationServiceTest`, `EmergencyAdminsCloseBootstrapTest`, `CreateRightsAcceptanceTest`,
`AuthorizationConfigurationBindingTest`, `StartupBannerAuthVisibilityTest`; host-starting suites left out.

## Frontend

Mutated only the changed line ranges of `src/pages/Settings/Rbac/RbacSettings.tsx`, against the specs in
`src/pages/Settings/Rbac/`.

### Accepted survivors

- Line 319, `sx={{ mb: 2 }}` on the emergency-admins info Alert to `sx={{}}`: removes a bottom margin. Spacing is not
  something a component test pins; the regenerated `rbac.png` screenshot shows it.
