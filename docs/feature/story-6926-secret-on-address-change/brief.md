# Product brief: story\-6926\-secret\-on\-address\-change

## Request

```text
Story #6926 (Epic 6349 S4): changing a connection's URL needs the tracker secret again, enforced in the backend. A save or validate of an existing connection whose address differs from the stored one is refused unless every secret of its sign-in method is sent with it; an OAuth connection is signed out by such a save. Edits that keep the address save without the secret. Authority: docs/feature/epic-6349-shared-settings/feature-delta.md (M19, M21, M22, M28, M31, M41, M43), design/design.md section 5 and the draft ADR-300.
```

## Work

M

```text
A stored tracker secret never travels to another host
```

### Rework

None.

## Promises

### P1

Outcome

```text
Saving or validating an existing connection with a changed address is refused by the backend unless every secret of its sign-in method is sent with it; nothing is saved and no call with the stored secret leaves Lighthouse.
```

#### Amendment

None.

### P2

Outcome

```text
An edit that keeps the address, such as a new name, saves and validates without the secret being entered again; with the secret sent, a changed address saves and validates.
```

#### Amendment

None.

### P3

Outcome

```text
Saving a changed address on an OAuth connection drops its stored sign-in, so nothing is fetched from the new address until someone signs in again; validating a changed address asks for a new sign-in.
```

#### Amendment

None.

### P4

Outcome

```text
On the connection page the secret field is empty and optional; after an address change Save and Validate stay disabled until the secret is typed, with a text that names the field as the page shows it, for example: The address changed. Enter the API Token again. For ServiceNow: The address changed. Enter the Password again.
```

#### Amendment

```text
Maintainer, 2026-12-22, answering the host's proposal in chat: yep makes sense
```

```text
The host proposed that the message uses the name of the field in question, because ServiceNow has a password and not a token; the maintainer agreed.
```

### P5

Outcome

```text
On the connection page, changing the address of an OAuth connection shows: Saving signs this connection out. Sign in again after saving.
```

#### Amendment

None.

### P6

Outcome

```text
The connection page links to the connection's own tab: Mapping and level defaults: Organization › Connection mapping ›
```

#### Amendment

None.

## Scope

None.

```text
Hiding the tracker's own error text (M21), an operator-set allowlist of tracker hosts (M22), asking for the secret on every save (replaced by M28).
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A caller that saves or validates a connection with a changed address and no secret is refused with 400 and told to enter the secret again, while an unchanged address saves as before.
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

M

```text
The customer's security ask is met at the API
```

##### Rework

None.

### S2

```text
After an OAuth connection's address is changed and saved, the connection needs a new sign-in and fetches nothing until then.
```

#### Promises

P3

#### Depends on

S1

#### Slice work

S

```text
A sign-in never outlives its address
```

##### Rework

None.

### S3

```text
The connection page asks for the token only while the address differs from the stored one, says why, warns that an OAuth connection is signed out, and links to the connection's mapping tab.
```

#### Promises

P4

P5

P6

#### Depends on

S2

#### Slice work

S

```text
The admin knows what to type and why
```

##### Rework

None.
