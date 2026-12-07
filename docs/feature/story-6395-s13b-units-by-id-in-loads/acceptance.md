# Acceptance brief: story\-6395\-s13b\-units\-by\-id\-in\-loads

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Loading a Feature's work shows only the id of its leaf unit; the unit's name still appears wherever a user sees it, taken through the unit reader, and the Team no longer arrives with the Feature.
```

```text
The oracle sees structure and load shape; it does not show that every screen, DTO and event still names the right unit, including for a Feature whose unit was renamed or removed.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A Portfolio no longer carries its Features: asking for a Portfolio's Features goes to Work Items and returns the same Features, and the rules over them (for example membership and limits) still hold; loading a Portfolio does not load the Feature graph.
```

```text
The oracle does not show every reader of a Portfolio's Features, nor that rules such as add, remove and cascade behave the same for an empty, large or archived Portfolio.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
A user sees no change and the stored data is unchanged: API responses, DTOs, snapshots, events and the database schema (tables, columns, keys, cascades) stay the same, and no existing test or architecture rule was loosened.
```

```text
Green tests do not show unchanged output on real data; edited or deleted tests could hide a change, and the oracle does not compare response bodies before and after.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
The architecture rules for B list no user, and the cross-context navigation list no longer contains Feature.Teams, FeatureWork.Team or Portfolio.Features, with the lists compared in both directions.
```

```text
A list can shrink while the navigation survives under another name, and a rule cannot prove that nothing else reaches the removed edges.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
The after-run for the unit side and the Portfolio load is on record in the KPI 13 measurements using the baseline's method, and the catalogue entries for these two navigations are closed.
```

```text
A recorded number does not show it was measured the same way as the baseline or that load really dropped; closed entries do not show the navigation is gone.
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
