# Architecture brief: story\-6755\-emergency\-admins\-close\-bootstrap

## Paradigm

object_oriented

## Shared records

None.

## Slices

### S1

#### Targets

Lighthouse\.Backend\/Lighthouse\.Backend\/Modules\/Access\/Application\/RbacAdministrationService\.cs

Extend

None.

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

#### Verification

```text
dotnet test Lighthouse.Backend/Lighthouse.Backend.Tests --filter FullyQualifiedName~EmergencyAdminsCloseBootstrapTest
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Through IRbacAdministrationService, with RBAC enabled, no System Admin stored and EmergencySystemAdminSubjects naming one subject: an ordinary signed-in user calls BootstrapCurrentUserAsSystemAdminAsync, GetAuthorizationSummaryAsync and the SystemAdminOrBootstrap guard check; the emergency admin calls the same; GetStatusAsync is read. The same calls are repeated with no emergency admin configured.
```

```text
With an emergency admin configured: the ordinary user's bootstrap fails with AlreadyBootstrapped and stores no System Admin, the summary says IsSystemAdmin false, the SystemAdminOrBootstrap check is refused; the emergency admin's summary says IsSystemAdmin true with CanCreateTeam true, the emergency admin can read an existing Team, and the check is allowed; status ReadyForEnablement is true when the premium gate is met while HasSystemAdmin stays false. With none configured: bootstrap succeeds, the summary says IsSystemAdmin true for any signed-in user, and the check is allowed, as today.
```

```text
With an emergency admin configured, an ordinary user can still bootstrap, is still reported as System Admin, or still passes the SystemAdminOrBootstrap check; or the emergency admin loses System Admin rights, cannot create or read Teams while no System Admin is stored; or with no emergency admin configured the bootstrap path stops working.
```

##### Promises

P1

#### Prefactoring

None.

#### Records

None.

### S2

#### Targets

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettings\.test\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdmins\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec cross-env TZ=Europe/Zurich vitest run --reporter=json src/pages/Settings/Rbac/RbacSettingsEmergencyAdmins.test.tsx
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Render the RBAC settings page with a status that has RBAC enabled, hasSystemAdmin false and hasEmergencyAdminConfigured true; then with hasEmergencyAdminConfigured false; then with hasSystemAdmin true.
```

```text
Emergency admins configured, none stored: no Become First System Admin button, no 'No System Admin is assigned yet.' text, and an info alert reading 'System Admins come from the server configuration (Emergency Admins). Grant System Admin to others below.' None configured, none stored: the 'No System Admin is assigned yet.' text and the button show, as today. A stored System Admin: neither block shows.
```

```text
The bootstrap button still shows while emergency admins are configured, the info alert is missing or shows in another state, or the button disappears when no emergency admin is configured.
```

##### Promises

P2

#### Prefactoring

None.

#### Records

None.

### S3

#### Targets

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettings\.tsx

Extend

None.

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdminManages\.test\.tsx

#### Verification

```text
pnpm --dir Lighthouse.Frontend exec cross-env TZ=Europe/Zurich vitest run --reporter=json src/pages/Settings/Rbac/RbacSettingsEmergencyAdminManages.test.tsx
```

#### Supports

None.

None.

None.

#### Public oracle

```text
Render the RBAC settings page with a status that has RBAC enabled, hasSystemAdmin false and hasEmergencyAdminConfigured true, and a users list with at least one user; then with hasEmergencyAdminConfigured false and hasSystemAdmin false.
```

```text
Emergency admins configured, none stored: the users are loaded and listed in the users table with their Grant action, and the SSO Groups section and the Everyone signed in section are shown, next to the info line. None configured, none stored: users are not loaded, the users table has no rows, and the SSO Groups and Everyone signed in sections are hidden, as today.
```

```text
With emergency admins configured and none stored the users table stays empty, or the SSO Groups or Everyone signed in section is hidden; or with none configured and none stored those sections or users appear.
```

##### Promises

P3

#### Prefactoring

None.

#### Records

None.

## ADRs

None.
