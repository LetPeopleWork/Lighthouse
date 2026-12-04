# Product brief: story\-6755\-emergency\-admins\-close\-bootstrap

## Request

```text
Story #6755 (from a customer security review, 2026-12-03): while no System Admin is stored in the database, the first signed-in user can make themselves System Admin. Configuring Authorization:EmergencySystemAdminSubjects does not stop this, because the check counts stored admins only. When emergency admins are configured, self-bootstrap is off: the endpoint refuses and the UI does not offer it; the configured people are the admins from the start. When none are configured, today's behaviour stays. Docs: recommend setting emergency admins for server deployments (Kubernetes, Docker). Maintainer scope decision (2026-12-04): close all three places that count stored admins only: the self-bootstrap call, the authorization summary that treats every signed-in user as System Admin while none is stored, and the SystemAdminOrBootstrap guard on licence import and clear.
```

## Work

S

```text
An operator who configures emergency admins knows that nobody else can take System Admin on a fresh database: no self-bootstrap, no blanket admin rights, no open licence upload.
```

### Rework

None.

## Promises

### P1

Outcome

```text
When at least one emergency admin is configured, nobody can take System Admin rights by being first on a fresh database: self-bootstrap is refused, signed-in users are not treated as System Admin just because none is stored, and licence import and clear need a System Admin; the configured emergency admins are the System Admins from the start. With none configured, today's behaviour stays.
```

#### Amendment

None.

### P2

Outcome

```text
When emergency admins are configured, the Access page does not offer self-bootstrap and says where the System Admins come from; with none configured it still offers Become First System Admin.
```

#### Amendment

None.

### P3

Outcome

```text
With emergency admins configured, the Access page lets the configured emergency admin manage access from the start: grant System Admin to others, map SSO groups and set system-wide rules, without a stored System Admin.
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
With RBAC enabled, at least one emergency admin configured and no System Admin stored, a signed-in user who is not an emergency admin cannot make themselves System Admin, is not reported as System Admin, and cannot import or clear the licence; the configured emergency admin keeps full System Admin rights from the start, including reading and creating Teams and Portfolios, and the RBAC status reports Ready. With no emergency admin configured, all of this behaves as before.
```

#### Promises

P1

#### Depends on

None.

#### Slice work

None.

### S2

```text
On Settings → Access, with emergency admins configured and no System Admin stored, the page offers no Become First System Admin button and instead shows an info line: System Admins come from the server configuration (Emergency Admins). Grant System Admin to others below. With none configured and no System Admin stored, the page still shows No System Admin is assigned yet. and the button.
```

#### Promises

P2

#### Depends on

None.

#### Slice work

None.

### S3

```text
On Settings → Access, with emergency admins configured and no System Admin stored, a configured emergency admin can manage access from the start: the System Admins users table lists the signed-in users with their Grant action, and the SSO Groups and Everyone signed in sections are shown, as they are once a System Admin is stored. With no emergency admin configured and none stored, those stay hidden as before.
```

#### Promises

P3

#### Depends on

None.

#### Slice work

None.
