# Product brief: story\-6737\-feature\-wip\-is\-a\-number

## Request

```text
I think we can remove the auto-adjust, it's not really used. Yes fold into story, and remove the "use" checkbox. default = 1, must be an int > 0. sketch is good apart from that.
```

## Work

S

```text
Feature WIP is one plain number per Team that forecasts use as they always did, with no setting that suggests a mode Lighthouse does not have
```

### Rework

None.

## Promises

### P1

Outcome

```text
Feature WIP is one whole number above 0: every Team has a Feature WIP that is a whole number greater than 0, default 1. There is no setting to switch Feature WIP off; saving or creating a Team with a Feature WIP of 0 or less is refused (400) and saves nothing.
```

#### Amendment

None.

### P2

Outcome

```text
No auto-adjust: Lighthouse no longer changes a Team's Feature WIP on a refresh. The automaticallyAdjustFeatureWIP field is still accepted on the API so existing clients keep working, and it has no effect.
```

#### Amendment

None.

### P3

Outcome

```text
Teams keep what forecasts use today: on upgrade every Team keeps the Feature WIP its forecasts use today. A Team that auto-adjusted keeps the value it was last given, and a Team stored with 0 (Use Feature WIP off) reads 1. No forecast changes.
```

#### Amendment

None.

### P4

Outcome

```text
The settings show only the number: Team settings and the create wizard show Feature WIP as one number field (in the instance's own words for Feature and WIP), with neither the Use checkbox nor the auto-adjust checkbox; the Team metrics view and docs/teams/edit.md say nothing about auto-adjusting.
```

#### Amendment

None.

## Scope

None.

```text
Dropping the FeatureWIP or AutomaticallyAdjustFeatureWIP columns (expand-only migrations: a later release).
```

## Decisions

```text
Maintainer 2026-11-29: remove the auto-adjust (hardly used) and the Use Feature WIP checkbox; Feature WIP defaults to 1 and must be an int > 0; auto-adjusting Teams keep their last adjusted value; the UI sketch (Flow Metrics configuration without both checkboxes) is approved.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A Team's Feature WIP is one whole number above 0 that no refresh changes; the settings show only that number
```

#### Promises

P1

P2

P3

P4

#### Depends on

None.

#### Slice work

S

```text
Feature WIP as one plain number, no auto-adjust
```

##### Rework

None.
