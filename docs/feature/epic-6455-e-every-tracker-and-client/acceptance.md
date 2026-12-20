# Acceptance brief: epic\-6455\-e\-every\-tracker\-and\-client

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
In Organization > Connection mapping, a ServiceNow connection shows only the Team level, a Linear connection only the first two levels, and a Jira, Azure DevOps or CSV connection every level.
```

```text
A test of one tracker or level count can pass while another tracker shows a wrong level, or while a custom number of levels is mishandled.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Adding, removing or copying item types on a level the connection cannot fill is refused with a message naming the tracker and the highest level it fills.
```

```text
The oracle may check refusal but not that the message names the right tracker and level, nor all three operations (add, remove, copy).
```

None.

None.

None.

#### E3

##### Promises

P1

```text
A newly created connection stores default item types only on the levels its tracker can fill (for example, none above Team for ServiceNow).
```

```text
A user cannot see stored defaults directly; the oracle may miss a level or tracker, or only check creation by one path.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Mapping rows already stored on a level a connection cannot fill disappear without any message or error, after an upgrade/start-up and after a level is added or removed; rows on fillable levels stay.
```

```text
Silent deletion is hard to tell from lost data; the oracle may not show that valid rows survive or that no warning appears.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
A level can still be added when no connection can fill it; the add is not refused.
```

```text
The oracle may only cover cases where some connection can fill the new level.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
The create form of a unit on a level, and the connection picker in a unit's edit form, list only connections whose tracker can fill that level.
```

```text
Lists may be checked for one level only; edit-form picker may differ from create form; current connection of an existing unit may be hidden.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
The server refuses creating a unit, or changing its connection, to a connection that cannot fill the unit's level, and the user sees the refusal.
```

```text
UI filtering can pass while a direct request still succeeds; the oracle may not cover the connection-change path.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
When no connection can fill the level, the form says so, names what the configured trackers fill, and points to Settings > Connections.
```

```text
Wording and the tracker list could be checked only for one configuration; the pointer may not be visible or navigable.
```

None.

None.

None.

#### E9

##### Promises

P3

```text
When the connection list cannot be loaded, the form shows exactly 'Could not load the connections. Reload the page to try again.' rather than an empty list or the no-connection message.
```

```text
A failing load may be confused with an empty list; slow-connection loading state is not covered by the promise.
```

None.

None.

None.

#### E10

##### Promises

P4

```text
A CSV connection can supply items of any level: a unit on any level above Teams reads the CSV rows whose type its level maps, and each row finds its parent via the Parent Reference Id column.
```

```text
Tests may cover two levels only; deeper levels and mixed types in one file may break.
```

None.

None.

None.

#### E11

##### Promises

P4

```text
On every level, the items of the level below roll up into their parent unit (for example progress/counts), for CSV data with more than two levels.
```

```text
Roll-up correctness across three or more levels is an end-to-end numeric result that a single-level check does not see.
```

None.

None.

None.

#### E12

##### Promises

P4

```text
The CSV documentation explains this for any number of levels, using the configured terminology names rather than fixed words.
```

```text
Docs can be checked for presence but not for correctness with a renamed terminology or more than two levels.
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
