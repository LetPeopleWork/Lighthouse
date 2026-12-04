# Acceptance brief: story\-6755\-emergency\-admins\-close\-bootstrap

## Slices

### S1

##### Covers

P1

```text
Access control is on, one emergency admin is configured and no System Admin is stored; another person signs in for the first time and asks to become the first System Admin.
```

```text
The request is refused as already set up, no System Admin is stored afterwards, and that person cannot manage access.
```

```text
A user who is first on a fresh server cannot take System Admin when the operator configured emergency admins.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

A\_signed\_in\_user\_cannot\_make\_themselves\_System\_Admin\_when\_an\_emergency\_admin\_is\_configured

```text
Bootstrap refused but a grant stored in a form that neither the status nor the access check reads.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on, one emergency admin is configured and no System Admin is stored; the emergency admin asks to become the first System Admin.
```

```text
The request is refused as already set up and stores nothing, and the emergency admin can still manage access.
```

```text
The configured emergency admin is System Admin from the start without a set-up step, and self-bootstrap is closed for everyone.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

The\_configured\_emergency\_admin\_needs\_no\_bootstrap\_and\_keeps\_System\_Admin\_rights

```text
Only one configured emergency admin is exercised; a rule that honours only the first configured subject would pass.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on and no System Admin is stored; the authorization summary is read for an ordinary signed-in user with one emergency admin configured, for that emergency admin, and for an ordinary user with none configured.
```

```text
The ordinary user is not System Admin when an emergency admin is configured; the emergency admin is System Admin; with none configured any signed-in user is System Admin, as before.
```

```text
Signed-in users no longer get blanket System Admin rights on a fresh server once emergency admins are configured, while the emergency admin does, and nothing changes without them.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

A\_signed\_in\_user\_is\_System\_Admin\_while\_none\_is\_stored\_only\_when\_no\_emergency\_admin\_is\_configured

```text
The System Admin flag is corrected while other blanket set-up rights remain in parts of the summary no row reads (Team and Portfolio creation are read by the next row).
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on, one emergency admin is configured, no System Admin is stored and one Team exists; the authorization summary is read for an ordinary signed-in user.
```

```text
The summary offers that user neither Team creation nor Portfolio creation.
```

```text
An ordinary user is not offered admin-only creation on a fresh server once emergency admins are configured.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

A\_signed\_in\_user\_is\_not\_offered\_to\_create\_a\_Team\_when\_an\_emergency\_admin\_is\_configured

```text
Other admin-only answers outside the summary keep the set-up phase answer for that user.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on and no System Admin is stored; the licence import-and-clear check is asked for an ordinary signed-in user with one emergency admin configured, for that emergency admin, and for an ordinary user with none configured.
```

```text
Refused for the ordinary user when an emergency admin is configured; allowed for the emergency admin; allowed for any signed-in user with none configured, as before.
```

```text
Licence upload and clear need a System Admin once emergency admins are configured; the emergency admin can still do both.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

Importing\_or\_clearing\_the\_licence\_is\_open\_to\_a\_signed\_in\_user\_only\_when\_no\_emergency\_admin\_is\_configured

```text
An endpoint that stops using this shared check for import or clear; the row reads the one check both endpoints use, not each endpoint.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on and no System Admin is stored; the status is read with a premium licence and an emergency admin, without a premium licence but with an emergency admin, and with a premium licence but no emergency admin.
```

```text
Ready only in the first case; the status never claims a stored System Admin; it reports whether an emergency admin is configured.
```

```text
The Access status shows the instance ready to enforce access once the licence allows it and emergency admins are configured, before anyone is stored as System Admin.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

Access\_is\_ready\_once\_the\_licence\_allows\_it\_and\_a\_System\_Admin\_is\_stored\_or\_configured

```text
A change to readiness when a System Admin is stored; that unchanged case is not read here.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on, no emergency admin is configured and no System Admin is stored; a person signs in for the first time and asks to become the first System Admin.
```

```text
The request succeeds, a System Admin is now stored, and that person can manage access.
```

```text
Instances without emergency admins keep today's first-user set-up.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

Without\_an\_emergency\_admin\_the\_first\_signed\_in\_user\_still\_becomes\_System\_Admin

```text
Bootstrap staying open after a System Admin is stored; that unchanged refusal is not read here.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on with a premium licence, one emergency admin is configured, no System Admin is stored and one Team exists; the authorization summary is read for the emergency admin.
```

```text
The emergency admin is System Admin and is offered both Team creation and Portfolio creation.
```

```text
The configured emergency admin can set up Teams and Portfolios on a fresh server without anyone being stored as System Admin.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

The\_configured\_emergency\_admin\_is\_offered\_to\_create\_Teams\_and\_Portfolios\_from\_the\_start

```text
The summary offers creation while the create check that guards the create endpoint still refuses; that check is not asked directly.
```

###### Obligations

None.

##### Covers

P1

```text
Access control is on with a premium licence, one emergency admin is configured, no System Admin is stored and one Team exists; the Team read check is asked for the emergency admin and for an ordinary signed-in user with no role.
```

```text
The emergency admin may read the Team; the ordinary user may not.
```

```text
The configured emergency admin sees existing Teams from the start, while other users still see only what they were given.
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/Access\/Application\/EmergencyAdminsCloseBootstrapTest\.cs

Only\_the\_configured\_emergency\_admin\_reads\_an\_existing\_Team\_while\_no\_System\_Admin\_is\_stored

```text
Team write and Portfolio read or write stay closed to the emergency admin; only Team read is asked.
```

###### Obligations

None.

### S2

##### Covers

P2

```text
An administrator opens Settings, Access while RBAC is on, Emergency Admins are configured on the server and no System Admin is stored.
```

```text
No Become First System Admin button and no 'No System Admin is assigned yet.' notice; an info alert reads 'System Admins come from the server configuration (Emergency Admins). Grant System Admin to others below.'
```

```text
The administrator is not offered a self-bootstrap the server would refuse, and learns that the System Admins are the configured Emergency Admins.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdmins\.test\.tsx

does not offer to become the first System Admin\, and says the System Admins come from the server configuration\, when Emergency Admins are configured and none is stored

```text
The info alert shows elsewhere on the page instead of in the place of the bootstrap block under the RBAC Status section.
```

###### Obligations

None.

##### Covers

P2

```text
A signed-in user opens Settings, Access while RBAC is on, no Emergency Admin is configured and no System Admin is stored.
```

```text
The 'No System Admin is assigned yet.' notice and the Become First System Admin button show as today; the configuration info line does not show.
```

```text
The first user can still make themselves System Admin when the server names no Emergency Admin.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdmins\.test\.tsx

still offers to become the first System Admin when no Emergency Admin is configured and none is stored

```text
The button shows but clicking it no longer starts the bootstrap; the click is pinned by the existing Access settings tests, not here.
```

###### Obligations

None.

##### Covers

P2

```text
An administrator opens Settings, Access while RBAC is on, a System Admin is stored and Emergency Admins are configured.
```

```text
Neither the bootstrap notice and button nor the configuration info line shows.
```

```text
Once a System Admin is stored the page shows no first-admin guidance.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdmins\.test\.tsx

shows neither the offer nor the configuration line once a System Admin is stored

```text
The info line also shows with a stored System Admin and no Emergency Admin configured; that combination is not rendered here.
```

###### Obligations

None.

### S3

##### Covers

P3

```text
An administrator opens Settings, Access while RBAC is on, Emergency Admins are configured, no System Admin is stored and Sam Rivera has signed in.
```

```text
Sam Rivera is listed in the System Admins users table with a Grant action, and the SSO Groups section (with its Group value field) and the Everyone signed in section are shown.
```

```text
The configured Emergency Admin can grant System Admin to others, map SSO groups and set the everyone-signed-in rule from the start, without a stored System Admin.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdminManages\.test\.tsx

lists the signed\-in users with their Grant action and shows the SSO Groups and Everyone signed in sections when an Emergency Admin is configured and none is stored

```text
A page that shows the users and admin sections whenever RBAC is on, regardless of whether any admin is in place; the companion test refuses that.
```

###### Obligations

None.

##### Covers

P3

```text
An administrator opens Settings, Access while RBAC is on, no Emergency Admin is configured, no System Admin is stored and Sam Rivera has signed in.
```

```text
The users are not requested and Sam Rivera is not listed; the SSO Groups and Everyone signed in sections stay hidden; the Become First System Admin offer is shown as today.
```

```text
Without configured Emergency Admins the Access page behaves as before: only the offer to become the first System Admin.
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Settings\/Rbac\/RbacSettingsEmergencyAdminManages\.test\.tsx

keeps the users unloaded and the SSO Groups and Everyone signed in sections hidden when no Emergency Admin is configured and none is stored

```text
A page that hides the sections and users in every no-stored-admin state, including with Emergency Admins configured; the companion test refuses that.
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
With at least one emergency admin configured, a user who is first on a fresh database cannot become System Admin by self-bootstrapping: the attempt is refused and they gain no System Admin rights.
```

```text
The oracle may only check the refusal response, not that the user still lacks System Admin rights afterwards.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
With emergency admins configured and no System Admin stored, a signed-in ordinary user is not treated as System Admin; admin-only actions stay unavailable to them.
```

```text
The oracle may not see every admin-only surface, only the ones it probes.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
With emergency admins configured, importing or clearing a licence is refused for non-System-Admins and allowed for System Admins.
```

```text
The oracle may not show both import and clear for both kinds of user.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
The configured emergency admins are System Admins from the first moment on a fresh database, with no bootstrap step needed.
```

```text
The oracle may not cover several emergency admins or a truly fresh database.
```

None.

None.

None.

#### E5

##### Promises

P1

```text
With no emergency admin configured, behaviour is unchanged: the first user can still self-bootstrap and the previous licence and admin rules apply.
```

```text
The oracle may not capture every old behaviour, so unintended changes could pass.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
With emergency admins configured, the Access page shows no Become First System Admin option and states where the System Admins come from.
```

```text
The oracle may check text presence only, not whether the wording is clear to a user, nor loading and failure states.
```

None.

None.

None.

#### E7

##### Promises

P2

```text
With no emergency admin configured, the Access page still offers Become First System Admin.
```

```text
The oracle may not see the button actually working end to end.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
With emergency admins configured and no System Admin stored, the configured emergency admin can use the Access page from the start to grant System Admin to others, map SSO groups and set system-wide rules.
```

```text
The oracle may not exercise all three actions end to end, nor an emergency admin on a truly fresh database, nor show that an ordinary user still cannot do them.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Own run, backend (EmergencyAdminsCloseBootstrapTest, RbacAdministrationServiceTest, CreateRightsAcceptanceTest, AuthorizationControllerTest; 249 passed, 0 failed) at HEAD 9ba788c12. Emergency admin configured: ordinary user bootstrap refused and not reported System Admin; emergency admin is System Admin with no bootstrap, can create/read Teams and Portfolios; licence import/clear guard (SystemAdminOrBootstrap) admits only the emergency admin; status Ready. No emergency admin: first user still bootstraps, any signed-in user is admin, licence allowed. Limit: service-port tests, no live host or fresh DB, import and clear seen via the guard check not HTTP calls.
```

### E2

met

#### Observations

```text
Own run, backend (EmergencyAdminsCloseBootstrapTest, RbacAdministrationServiceTest, CreateRightsAcceptanceTest, AuthorizationControllerTest; 249 passed, 0 failed) at HEAD 9ba788c12. Emergency admin configured: ordinary user bootstrap refused and not reported System Admin; emergency admin is System Admin with no bootstrap, can create/read Teams and Portfolios; licence import/clear guard (SystemAdminOrBootstrap) admits only the emergency admin; status Ready. No emergency admin: first user still bootstraps, any signed-in user is admin, licence allowed. Limit: service-port tests, no live host or fresh DB, import and clear seen via the guard check not HTTP calls.
```

### E3

met

#### Observations

```text
Own run, backend (EmergencyAdminsCloseBootstrapTest, RbacAdministrationServiceTest, CreateRightsAcceptanceTest, AuthorizationControllerTest; 249 passed, 0 failed) at HEAD 9ba788c12. Emergency admin configured: ordinary user bootstrap refused and not reported System Admin; emergency admin is System Admin with no bootstrap, can create/read Teams and Portfolios; licence import/clear guard (SystemAdminOrBootstrap) admits only the emergency admin; status Ready. No emergency admin: first user still bootstraps, any signed-in user is admin, licence allowed. Limit: service-port tests, no live host or fresh DB, import and clear seen via the guard check not HTTP calls.
```

### E4

met

#### Observations

```text
Own run, backend (EmergencyAdminsCloseBootstrapTest, RbacAdministrationServiceTest, CreateRightsAcceptanceTest, AuthorizationControllerTest; 249 passed, 0 failed) at HEAD 9ba788c12. Emergency admin configured: ordinary user bootstrap refused and not reported System Admin; emergency admin is System Admin with no bootstrap, can create/read Teams and Portfolios; licence import/clear guard (SystemAdminOrBootstrap) admits only the emergency admin; status Ready. No emergency admin: first user still bootstraps, any signed-in user is admin, licence allowed. Limit: service-port tests, no live host or fresh DB, import and clear seen via the guard check not HTTP calls.
```

### E5

met

#### Observations

```text
Own run, backend (EmergencyAdminsCloseBootstrapTest, RbacAdministrationServiceTest, CreateRightsAcceptanceTest, AuthorizationControllerTest; 249 passed, 0 failed) at HEAD 9ba788c12. Emergency admin configured: ordinary user bootstrap refused and not reported System Admin; emergency admin is System Admin with no bootstrap, can create/read Teams and Portfolios; licence import/clear guard (SystemAdminOrBootstrap) admits only the emergency admin; status Ready. No emergency admin: first user still bootstraps, any signed-in user is admin, licence allowed. Limit: service-port tests, no live host or fresh DB, import and clear seen via the guard check not HTTP calls.
```

### E6

met

#### Observations

```text
Own run, frontend vitest on src/pages/Settings/Rbac/RbacSettings* and RbacService.test.ts: 8 files, 63 tests passed. Emergency admins configured and none stored: no Become First System Admin button, info alert says System Admins come from the server configuration; users listed with Grant, SSO Groups and Everyone signed in sections shown. None configured: No System Admin is assigned yet text and button remain; sections hidden. Limit: component render only, no browser, no loading/failure states, no end-to-end click of the button or of group mapping.
```

### E7

met

#### Observations

```text
Own run, frontend vitest on src/pages/Settings/Rbac/RbacSettings* and RbacService.test.ts: 8 files, 63 tests passed. Emergency admins configured and none stored: no Become First System Admin button, info alert says System Admins come from the server configuration; users listed with Grant, SSO Groups and Everyone signed in sections shown. None configured: No System Admin is assigned yet text and button remain; sections hidden. Limit: component render only, no browser, no loading/failure states, no end-to-end click of the button or of group mapping.
```

### E8

met

#### Observations

```text
Own run, frontend vitest on src/pages/Settings/Rbac/RbacSettings* and RbacService.test.ts: 8 files, 63 tests passed. Emergency admins configured and none stored: no Become First System Admin button, info alert says System Admins come from the server configuration; users listed with Grant, SSO Groups and Everyone signed in sections shown. None configured: No System Admin is assigned yet text and button remain; sections hidden. Limit: component render only, no browser, no loading/failure states, no end-to-end click of the button or of group mapping.
```
