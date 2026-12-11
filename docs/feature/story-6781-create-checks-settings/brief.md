# Product brief: story\-6781\-create\-checks\-settings

## Request

```text
Story 6781: creating a Team or Portfolio checks the same settings rules as editing it, and the create screens show a refusal (design/design.md, maintainer decisions 2026-12-10)
```

## Work

M

```text
A setting an edit would refuse is refused at create too, and the person sees why
```

### Rework

None.

## Promises

### P1

Outcome

```text
Creating a Team with a setting that editing a Team refuses (staleness outside 0 to 365 days, an invalid forecast filter or blocked rule set, an invalid cycle time on a Premium license) is refused with the same status and the same text as the edit, and no Team is stored.
```

#### Amendment

None.

### P2

Outcome

```text
Creating a Portfolio with a setting that editing a Portfolio refuses (staleness outside 0 to 365 days, an invalid blocked rule set) is refused with the same status and the same text as the edit, and no Portfolio is stored.
```

#### Amendment

None.

### P3

Outcome

```text
Somebody whose create of a Team or Portfolio is refused, in the create wizard or in the create form (also when cloning), sees the server's own words in the error box that screen already has, stays on the screen with what they entered, and the box clears when they try again.
```

#### Amendment

None.

### P4

Outcome

```text
Everything else stays: a create that leaves the settings out or uses valid ones succeeds as today, and what an edit refuses, in which order and with which text is unchanged.
```

#### Amendment

None.

## Scope

```text
Team create, Portfolio create, and how the create wizard and the create form (new and clone) show a refusal.
```

```text
New rules; checks that a Portfolio edit does not run today; what a free-tier create does with cycle times; the validate endpoints; stored units; a new look for errors; the value objects of Story 6782; a release note.
```

## Decisions

```text
Maintainer 2026-12-10: a refusal shows in the error box both the create wizard and the create form already have, in the server's words; while saving, as today; the person stays, the input is kept, the box clears on the next try. Rigor standard. No release note.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
Creating a Team with a setting an edit refuses answers 400 with the edit's text
```

#### Promises

P1

P4

#### Depends on

None.

#### Slice work

None.

### S2

```text
Creating a Portfolio with a setting an edit refuses answers 400 with the edit's text
```

#### Promises

P2

P4

#### Depends on

None.

#### Slice work

None.

### S3

```text
The create wizard and the create form show a refused create in their error box, in the server's words
```

#### Promises

P3

#### Depends on

None.

#### Slice work

None.
