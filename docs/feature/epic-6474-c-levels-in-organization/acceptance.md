# Acceptance brief: epic\-6474\-c\-levels\-in\-organization

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
As a signed-in user I open Organization and see the tab named 'Structure & terms' (no longer 'Terminology'), with a Levels box above the Terminology list saying 'Your organization has two levels.'
```

```text
An oracle on the box text does not see tab naming, order of box versus list, or what a non-admin user sees.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Each level row shows its number, unit (singular · plural), item (singular · plural) in my configured words, and 'Where the work is done' for level 1 or 'Groups the level below' for level 2; there is no types column and, for a read-only viewer, no Edit.
```

```text
Does not see custom terminology renders, or that words stay the configured ones rather than defaults.
```

None.

None.

None.

#### E3

##### Promises

P1

```text
While levels load the box is dimmed under a small spinner and shows no level names; if loading fails it reads 'Could not load the levels.' with a Try again that works.
```

```text
Does not see a slow connection showing stale or empty-looking names, or that Try again actually recovers.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
Any signed-in user, not only admins, can read the levels from GET /api/latest/levels.
```

```text
Does not see access for a non-admin, non-premium user or an unauthenticated refusal.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
A System Admin sees an 'After the upgrade' box on Structure & terms above Levels; a unit reading no item types gives a line naming unit and connection with a button to that unit's settings, which disappears by itself once a type is ticked and has no dismiss.
```

```text
Does not see the line leaving after ticking a type in the real settings, or lack of a Dismiss control.
```

None.

None.

None.

#### E6

##### Promises

P2

```text
A type that sits on both levels of a connection gives the line 'On {connection}, {type} is a {work item} type and a {feature} type...' in configured words; Dismiss hides it for all admins, not just me.
```

```text
Does not see a second admin's view after dismiss, or exact wording with renamed terms.
```

None.

None.

None.

#### E7

##### Promises

P2

```text
With no lines, or while loading, there is no box; if the notes fail to load a single line reads 'Could not load the upgrade notes.' with Try again; non-admin users never see the box.
```

```text
Does not see a non-admin session, or the loading look versus an empty box.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
A Premium System Admin clicks Edit on a level row, gets a 'Rename level N' dialog with unit and item singular and plural; one save publishes one LevelRenamed and every screen then shows the new words.
```

```text
Does not see screens beyond the Levels box adopting the words, or exactly one event per save.
```

None.

None.

None.

#### E9

##### Promises

P3

```text
In the rename dialog an empty field disables Save with 'Needs a name'; a failed save keeps the dialog open showing 'Could not save. Try again.'
```

```text
Does not see whether typed input survives the failed save.
```

None.

None.

None.

#### E10

##### Promises

P3

```text
On the free tier Edit is disabled with the same Premium explanation the Terminology list shows; users who are not System Admins see no Edit at all.
```

```text
Does not see explanation text parity with the Terminology list or role-based hiding for a Premium non-admin.
```

None.

None.

None.

#### E11

##### Promises

P3

```text
The Terminology list no longer lists Team(s), Work Item(s), Portfolio(s), Feature(s); PUT /terminology refuses those eight terms; level names are written via PUT /levels/{id}/names, requiring Premium and System Admin.
```

```text
Does not see direct API refusal for each of the eight terms, or refusal for non-admin and free-tier callers on the levels endpoint.
```

None.

None.

None.

#### E12

##### Promises

P4

```text
A System Admin on any licence sees Remove for level 2; while it holds Portfolios Remove is disabled with 'Delete the {n} {Portfolios} first to remove this level.' using the right count and configured word.
```

```text
Does not see free-tier admins, or count updating after deleting Portfolios.
```

None.

None.

None.

#### E13

##### Promises

P4

```text
With level 2 empty, Remove asks 'Remove the {Portfolio} level? Lighthouse then shows {Teams} only.'; cancelling changes nothing; confirming leaves the Levels box showing level 1 only.
```

```text
Does not see that cancel leaves state unchanged after reload.
```

None.

None.

None.

#### E14

##### Promises

P4

```text
After removal the box offers '+ Add a level above {Teams}', free on every licence, and using it brings back level 2 with Portfolio, Portfolios, Feature, Features.
```

```text
Does not see a free-tier add, or seeded names versus previously renamed words.
```

None.

None.

None.

#### E15

##### Promises

P4

```text
While level 2 is removed no screen offers Portfolios, Features or Deliveries, creating a Portfolio is refused, and Teams keep throughput, flow metrics and forecasts unchanged.
```

```text
Does not see every screen and navigation entry, nor numeric equality of Team metrics before and after.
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
