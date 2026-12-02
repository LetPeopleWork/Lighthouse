# Acceptance brief: story\-6735\-s05h\-b2\-terminology\-store

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Terminology names shown in the product still come out the same after the internal callers switch to narrower, role-specific data access; a user sees no difference in any terminology label.
```

```text
User view cannot see which data port a caller uses or whether new code reaches the generic repository; only a structural architecture rule can show that.
```

no

no

None.

#### E2

##### Promises

P2

```text
Terminology answers come back in the same order as before, sorted by Id, for every terminology lookup a user triggers.
```

```text
Only the orderings the capture exercises are seen; ordering under ties or with many rows is not visible from a single screen.
```

yes

no

None.

#### E3

##### Promises

P2

```text
After a level is written, its terminology rows match that level change exactly as before: the same rows are written and none are missing or extra.
```

```text
User view sees the resulting labels but not the rows written underneath; a missing or duplicate hidden row with the same visible label is not observable.
```

yes

no

None.

#### E4

##### Promises

P2

```text
Filtered terminology lookups return the same matching answers on SQLite and on Postgres, as they did before.
```

```text
User view sees answers, not where the filter ran; whether the condition reached the database rather than being applied in memory is only visible to query capture, and only on the two providers exercised.
```

no

yes

None.

#### E5

##### Promises

P3

```text
No screen, API route, response field or usage-data event changes for the user: every terminology screen and API answer looks as it did before this change.
```

```text
Only the screens and routes captured are seen; an unexercised route or response field can change without a captured observation.
```

yes

no

None.

#### E6

##### Promises

P3

```text
The set of usage-data events a user can produce stays the same: this change adds no new event.
```

```text
Usage-data emission is seen only when the captured flows trigger it; an event fired in an uncaptured flow is not observable from the user view.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

None.
