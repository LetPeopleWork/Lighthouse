# Product brief: bug\-6921\-key\-scopes\-on\-every\-level

## Request

```text
Bug 6921: in Settings, API Keys, a scope row of type System leaves the Create button disabled, so no key limited to System Admin can be created there. Also, the Scopes column of the key list shows a unit on a level above the Portfolios as a number, for example Portfolio #7, instead of its name.
```

## Work

S

```text
Create a key limited to System Admin, and read every unit's name in the key list
```

### Rework

None.

## Promises

### P1

Outcome

```text
In the Create New API Key dialog a System scope is complete once its access is chosen: Create is enabled and the created key is limited to System Admin; its target stays empty and disabled, and a unit scope still needs its unit
```

#### Amendment

None.

### P2

Outcome

```text
The Scopes column of the key list shows the name of the unit of each scope, on every level; a unit that cannot be loaded keeps its number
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
A key limited to System Admin can be created in the dialog, and the key list names the unit of every scope, on any level
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.
