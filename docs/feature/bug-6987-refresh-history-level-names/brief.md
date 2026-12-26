# Product brief: bug\-6987\-refresh\-history\-level\-names

## Request

```text
Refresh History still uses fixed names Teams and Portfolio and we should make this more generic. (Bug 6987: Refresh History uses hardcoded Level Names)
```

## Work

S

```text
An administrator reads Refresh History in the organisation's own names for its levels
```

### Rework

None.

## Promises

### P1

Outcome

```text
Every unit in Refresh History is named by its own level's word, also on levels above the second and for refreshes recorded before this change, as long as the level names can be read
```

#### Amendment

```text
The maintainer, asked on 2026-12-26 after the first user check
```

```text
Keep the fallback: it only happens while that one request fails, reloading fixes it, and it is the shared fallback other pages with level names use too
```

### P2

Outcome

```text
Entries run from the lowest level up, by name within a level, with the forecasts last
```

#### Amendment

None.

### P3

Outcome

```text
The spinner stays until the history and the level names are both answered; when only the level names cannot be read, the Terminology words stand in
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
Refresh History names every unit by the word its organisation gave the unit's level, on any level
```

#### Promises

P1

P2

P3

#### Depends on

None.

#### Slice work

None.
