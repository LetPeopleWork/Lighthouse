# Acceptance brief: bug\-6951\-emergency\-admin\-key\-limits

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
An Emergency Admin's API key limited to one team or one portfolio can use that unit at the access the limit names: a read limit lets it read that unit but not change it, and a write limit lets it read and change that unit.
```

```text
It does not show every operation a unit offers, the key's behaviour for levels above Portfolio or for keys with several limits, or what the key list and dialogs display.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
The same limited key gets nothing from any other team or portfolio: requests to read or change one are refused, and lists show only what its limits cover.
```

```text
A refusal or a filtered list in the exercised places does not show that every other list, search or cross-unit view hides the data too, nor what the refusal message says.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
A key limited to teams or portfolios cannot do what only a System Admin can do, such as manage who has access, change system settings or connections, create teams or portfolios, replace the license, or create a key with more rights than its own, even though its owner is an Emergency Admin.
```

```text
Only the System Admin actions actually exercised are shown to be refused; it does not show that no other system-wide action stays open, and it does not cover listing or deleting the owner's keys.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
The Emergency Admin, signed in as themselves, keeps full System Admin rights, also when no System Admin role is stored for them and when they own limited keys.
```

```text
It does not show a real identity-provider sign-in or the screens the person sees, only the rights the application grants that signed-in person.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
An Emergency Admin's key without limits, and their key with a System limit, keep full System Admin rights, also when no System Admin role is stored for them.
```

```text
The promise does not say whether a System limit with read access only still grants full rights; a check of a write System limit alone leaves that case unseen.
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
