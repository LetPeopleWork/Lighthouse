# Acceptance brief: epic\-6474\-b\-one\-refresh

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
After the upgrade, every Portfolio's settings page and API answer shows the same values as before (default-size guess, size estimate, feature owner, dependency fields and their follow-the-default sources, ignore-dependencies, owning team), and a saved change is still shown after reload.
```

```text
An oracle that checks the payload shape does not see a default-size guess or forecast fingerprint lost or reset for an existing Portfolio during the move, or a changed value that reads back stale.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
A Portfolio's forecast answers (how-many and when) are the same after the upgrade as before it, and a forecast is not needlessly recomputed or wrongly kept stale because the stored input fingerprint moved.
```

```text
A payload or schema oracle does not see whether the moved fingerprint still tells the system correctly when forecast inputs changed; the user sees only a forecast that is stale or recomputed without cause.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
Refreshing a Team and refreshing a Portfolio each run the steps that belong to their level, and the numbers a user sees for every unit (pinned numbers) are the same as before, with no step run twice or skipped.
```

```text
An oracle that checks one refresh path does not see a step skipped or duplicated for one level, or a pinned number that changes only for some units.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
A refresh publishes the same events in the same order as before, and units still queue for update under the same keys, so a user triggering a refresh sees the same progress and results and no duplicate or lost update.
```

```text
Event order and queue keys are seen only across a whole refresh; an oracle on single steps does not see a reordering, a missing event, or two refreshes of one unit running at once.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
Settings, Organization, Refresh shows one value per level (not two refresh types with three numbers each), in minutes, named in the configured words, with 300 on a new install, and Start Delay is no longer shown as an organisation setting.
```

```text
A test of the stored values does not see the screen: labels in the configured words, one row per level, and the absence of the old fields and of Start Delay.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
After the upgrade, each level's value equals its old Interval plus Refresh After, so no Team or Portfolio refreshes less often than before.
```

```text
A fresh-install oracle does not see an upgraded installation with non-default old numbers, including different values per level and edge values.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
A unit's refresh is requested no later than the moment its data reaches its level's value (checked first after Start Delay, and at a value of 1 minute not later than that minute); a slow or failed tracker fetch may still leave data older, and the user is not told otherwise.
```

```text
Timing needs a clock-driven observation across units of different ages and levels; a single-moment check does not see a unit that waits too long, or one refreshed too early after startup.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
Permissions, free-tier limits, report owners and snapshot owners behave as before for every Team and Portfolio; stored values, wire values, statuses and API answers are unchanged and System Admin is unchanged.
```

```text
An oracle on one unit level does not see a permission, limit, report owner or snapshot owner that changes for the other level, or a changed status or wire value.
```

None.

None.

None.

#### E9

##### Promises

P4

```text
When a free-tier limit blocks adding a unit, the message names that level's configured unit word, in plural, or singular when the limit is 1.
```

```text
A check with default words does not see a renamed unit word or a limit of 1, and does not see the same message wrongly worded for the other level. This is a changed value, not a regression.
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
