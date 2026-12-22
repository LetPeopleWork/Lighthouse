# Acceptance brief: story\-6926\-secret\-on\-address\-change

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Saving or validating an existing connection with a changed address is refused by the backend when the request does not carry every secret of its sign-in method, and the refused save stores nothing.
```

```text
Does not show outbound calls to a real tracker; only the public API responses and stored values on a fresh database are captured.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A refused save or validation with a changed address makes no call with the stored secret to the new address.
```

```text
Does not show a call that the harness does not capture; absence of an outbound request is asserted only through the public responses.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
An edit that keeps the address, such as a new name, saves and validates without the secret being entered again.
```

```text
Does not show the same edit on an OAuth connection, which has its own sign-in rule under P3.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
With the secret sent along, a changed address saves and validates.
```

```text
Does not show the validation result against a real tracker at the new address; only the public response is captured.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
Saving a changed address on an OAuth connection drops its stored sign-in, so nothing is fetched from the new address until someone signs in again.
```

```text
Does not show fetches from the new address after a later sign-in, or the sign-in flow itself.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
Validating a changed address on an OAuth connection asks for a new sign-in.
```

```text
Does not show the response wording a user sees or whether the new sign-in restores validation.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
After a change of address on the connection page, Save and Validate stay disabled until the token field is typed into, and the page shows the text: The address changed. Enter the token again.
```

```text
Does not show the page before the address is changed, nor whether the disabled controls look disabled; no browser is available.
```

None.

None.

None.

#### E8

##### Promises

P5

```text
Changing the address of an OAuth connection on the connection page shows the text: Saving signs this connection out. Sign in again after saving.
```

```text
Does not show whether the text disappears after a save, or the same text on a non-OAuth connection.
```

None.

None.

None.

#### E9

##### Promises

P6

```text
The connection page links to the connection's own tab, labelled as supplied in the promise: Mapping and level defaults: Organization › Connection mapping ›
```

```text
The promise text ends in a bare chevron, so the link's full target label is not fixed; the row covers only the visible label and not where the link leads.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
