# Product brief: epic\-6474\-c\-levels\-in\-organization

## Request

```text
Epic 6474 feature C: slices 05, 05b, 06 and 15 of docs/feature/epic-6474-one-structure, as agreed in the slice walk-through of 2026-11-27 (feature-delta.md, 'Slice walk-through at the start of DELIVER'). Organization shows the two levels on a tab renamed 'Structure & terms'; System Admins see an 'After the upgrade' notice; a System Admin with Premium renames a level's unit and item there; an empty level 2 can be removed and added back.
```

## Work

L

```text
Admins see and name the structure Lighthouse holds in one place, and an organization that works with Teams only can remove the level above, so Epic 6455 can add and remove further levels with the same verbs.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Organization's tab 'Terminology' is renamed 'Structure & terms' and opens with a read-only Levels box above the Terminology list. The box reads 'Your organization has two levels.' and shows one row per level with the level number, its unit (singular · plural), its item (singular · plural) in the configured words, and 'Where the work is done' for level 1 or 'Groups the level below' for level 2; no types column and no Edit. While the levels load, the box dims under a small spinner and shows no names; when they cannot be loaded it reads 'Could not load the levels.' with Try again. GET /api/latest/levels returns the levels to any signed-in user (slice 05, ADO Story 6487).
```

#### Amendment

None.

### P2

Outcome

```text
System Admins see one box 'After the upgrade' on Structure & terms, above Levels, with two kinds of line, each naming the connection. A unit that reads no item types: '{unit} ({connection}) reads no {work item} types and is not refreshed until one is ticked.' with a button to that unit's settings; it leaves by itself once a type is ticked and cannot be dismissed. A type on both levels of a connection: 'On {connection}, {type} is a {work item} type and a {feature} type. {Teams} and {Portfolios} read it as before. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker.'; Dismiss hides that line for all admins. With no lines there is no box; while loading there is no box; when the notes cannot be loaded one line reads 'Could not load the upgrade notes.' with Try again. Other users never see the box (slice 05b, ADO Story 6503).
```

#### Amendment

None.

### P3

Outcome

```text
A System Admin with Premium renames a level: an Edit button per level row opens a 'Rename level N' dialog with the unit and the item, each singular and plural; one save per level publishes one LevelRenamed and every screen then shows the new words. An empty field disables Save with 'Needs a name'; a failed save keeps the dialog open with 'Could not save. Try again.' On the free tier the Edit button is disabled with the same Premium explanation the Terminology list shows; users who are not System Admins see no Edit. The Terminology list no longer lists the eight structure terms (Team, Teams, Work Item, Work Items, Portfolio, Portfolios, Feature, Features), and PUT /terminology refuses them; level names are written through PUT /levels/{id}/names, Premium and System Admin (slice 06, ADO Story 6488).
```

#### Amendment

None.

### P4

Outcome

```text
A System Admin on any licence can remove level 2 while it holds no Portfolios. While it holds Portfolios its Remove button is disabled with 'Delete the {n} {Portfolios} first to remove this level.' When it is empty, Remove asks 'Remove the {Portfolio} level? Lighthouse then shows {Teams} only.' and nothing changes on cancel. After removal the Levels box shows level 1 only and '+ Add a level above {Teams}', free on every licence, which brings back level 2 with the seeded names (Portfolio, Portfolios, Feature, Features). While level 2 is removed, no screen offers Portfolios, Features or Deliveries, creating a Portfolio is refused, and Teams keep their throughput, flow metrics and forecasts unchanged (slice 15, ADO Story 6497).
```

#### Amendment

None.

## Scope

None.

```text
The first-run 'Teams only' choice in the set-up (slice 11, feature D); item types and Connection mapping (slices 08, 08b, 09); a third level (Epic 6455); clients' commands for levels (slice 14).
```

## Decisions

```text
Maintainer, 2026-12-01: a level 2 added back after removal gets the seeded names (Portfolio, Portfolios, Feature, Features), not the names it had before.
```

#### Status

Confirmed


```text
Maintainer, 2026-11-27: renaming levels stays Premium and System Admin only, like the rest of Terminology (reverses M7 and D16). Removing level 2 and adding it back are free on every licence, System Admin only.
```

#### Status

Confirmed


```text
Maintainer, 2026-11-27: Teams only is removing the empty level 2, not a switch; the hidden-level API of A-D17 (404 level-switched-off), refresh pauses for hidden units and the off-level row on Connection mapping fall away.
```

#### Status

Confirmed


```text
The per-level Data Freshness values stay on Settings, Refresh and ordering in this feature: the Levels box is read-only apart from Rename and Remove, and no level page exists yet. They move once a level has its own page (Epic 6476 or 6455). Taken in AFK mode; the maintainer may revisit.
```

#### Status

Proposed


## Journey

None.

## Slices

### S1

```text
Organization's 'Structure & terms' tab shows the two levels in the configured words, with their loading and failure looks (slice 05).
```

#### Promises

P1

#### Depends on

None.

#### Slice work

M

```text
Admins see the structure Lighthouse holds.
```

##### Rework

None.

### S2

```text
A System Admin sees what the upgrade found (units that need a type, types on both levels) and can reach each unit or dismiss the type lines (slice 05b).
```

#### Promises

P2

#### Depends on

S1

#### Slice work

M

```text
Admins learn what the upgrade changed and what needs their action.
```

##### Rework

None.

### S3

```text
A Premium System Admin renames a level's unit and item from the Levels box and every screen shows the new words; the Terminology list stops listing structure terms (slice 06).
```

#### Promises

P3

#### Depends on

S1

#### Slice work

M

```text
The structure is named where it is seen, once.
```

##### Rework

None.

### S4

```text
A System Admin removes an empty level 2 and Lighthouse shows Teams only; Add a level above brings it back with the seeded names (slice 15).
```

#### Promises

P4

#### Depends on

S3

#### Slice work

M

```text
An organization that works with Teams only gets a structure that matches it.
```

##### Rework

None.
