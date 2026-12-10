# Product brief: story\-6384\-s10b\-owner\-writes

## Request

```text
Story 6384 S10 feature B: the writes that Work Items owns move to Work Items, and inner code takes a unit's connection as a parameter, as cut in design/feature-b-recut.md (B1 to B4)
```

## Work

M

```text
Work Items alone writes the manual Feature order, the demo's blocked history and Feature work; the tests and inner readers no longer depend on a unit holding its connection
```

### Rework

None.

## Promises

### P1

Outcome

```text
The Lighthouse maintainer and the CI build can rely on Work Items alone writing the manual Feature order: both writers (the ranking service and the rank seeder) go through one port in Work Items' Contracts. A reorder still changes only the moved places, in one transaction with the Postgres retry, and the seeder still fills only where the rank is empty. Set-up's list of writers into another context's tables loses all 13 of its lines.
```

#### Amendment

None.

### P2

Outcome

```text
The maintainer and the CI build can rely on Work Items alone writing the demo's blocked history, which still comes before the snapshots, and on deleting a Team still removing its Feature work. The database removes it by its cascade, as today, so the explicit delete in the Team repository goes and no new reaction to a deleted unit is added.
```

#### Amendment

None.

### P3

Outcome

```text
Every test puts a Team or Portfolio on its connection through one test helper, so a test no longer depends on a unit holding its connection as a navigation. The tests keep their meaning and their results.
```

#### Amendment

None.

### P4

Outcome

```text
Inner code that needs only a unit's connection, or only its id (write-back, delivery sources and rules, forecast filter, blocked rules, stage rules, connection health, the one-CSV-Team licence check) takes it as a parameter. The entry point still takes it from the unit and hands it down: one source, the same loaded object, and no extra database read per row or per item.
```

#### Amendment

None.

### P5

Outcome

```text
For slices S1 to S4, nothing the user or a client sees changes: no schema change (the pending-model-changes check stays green and unmodified on both providers), no API route, DTO shape or response change, foreign keys and cascades unchanged, events and snapshot values unchanged, the manual Feature order, the demo data and deleting a Team behave as today. No rule or baseline list is loosened. The one exception is S5, which changes only the estimate shown for a Feature's child items of a Team that inherits its estimation field.
```

#### Amendment

```text
Maintainer, 2026-12-10 (M2 decision in feature-delta.md)
```

```text
M2 is fixed inside this Story as S5, so P5 holds for S1 to S4 and S5 is the one named exception.
```

### P6

Outcome

```text
Someone who opens a Feature's child items (GET /features/{id}/workitems) sees each item's estimate also when its Team inherits the estimation field from the connection, the same estimate the Team's own metrics show. Items of a Team with its own estimation field, or with none, show what they show today.
```

#### Amendment

None.

## Scope

```text
Re-cut slices B1 to B4 of Story 6384 S10: the manual Feature order written by Work Items (B1), the demo's blocked history written by Work Items and the explicit Team-delete of Feature work removed (B2), tests putting a unit on its connection through one helper (B3), and inner readers taking the connection as a parameter (B4). Persona: the Lighthouse maintainer and the CI build; no end-user change.
```

```text
S5: fix the missing estimate on a Feature's child items (the bug M2 in the re-cut), inside this Story and without an ADO Bug (maintainer, 2026-12-10).
```

```text
Feature C (re-cut slices C1 to C3: connectors and refresh taking a unit on its connection, inherited settings answered by it, and removing the Team and Portfolio navigation to their connection). Maintainer chose option a for M1, so feature C runs later as its own feature; it is out of this feature and the unit-to-connection navigation stays here.
```

```text
Any schema change, migration, API route or DTO change, new domain event, change to foreign keys or cascades; the other navigations on the ownership baseline list (such as Portfolio.OwningTeam, WorkItem.Team, LeafCapacity.Team, Delivery.Portfolio); and the writers W4 and W5 that stay on the rule list.
```

## Decisions

```text
Feature B is cut into B1 to B4 and feature C into C1 to C3 (re-cut by DESIGN, 2026-12-10, measured on HEAD ec226f303). Feature C is out of this feature.
```

#### Status

Confirmed


```text
Rigor is standard for all four slices (maintainer, 2026-12-05): acceptance designer and crafter sonnet, reviewers haiku.
```

#### Status

Confirmed


```text
Deleting a Team needs no new reaction in Work Items: the database cascade already removes the Feature work before a reaction to the delete event could run, so the explicit delete in the Team repository goes (re-cut B2).
```

#### Status

Confirmed


```text
Order: B1 and B2 stand alone in either order; B3 (tests only) lands before B4 so no test is edited twice. The entry point still takes the connection from the unit and hands it down, so nothing reads by id yet (re-cut, Order section).
```

#### Status

Confirmed


```text
Logical ownership only, no physical separation; database foreign keys and cascades stay (Epic decision D-6264-13). The ratchet lists only shrink, and each ratchet lands in the slice that shrinks its list (ADR-268).
```

#### Status

Confirmed


```text
Work Items' port for the manual order sits in its Contracts, next to set-up's existing unit-refresh port, and covers both writers; the adapter owns the transaction (re-cut B1).
```

#### Status

Confirmed


```text
Maintainer, 2026-12-10: M1 is option a (a unit together with its connection answers an inherited setting), so feature C runs later and S3 and S4 stay in this feature. M2 is fixed inside this Story as S5, without an ADO Bug.
```

#### Status

Confirmed


## Journey

```text
The maintainer opens the CI result after each slice and sees the ownership baseline list shrink, the behaviour tests unchanged and, for slices that change a load, the read-counting tests green.
```

```text
Not supplied
```

## Slices

### S1

```text
The two Feature-order writers no longer touch the database from set-up: the ranking service and the rank seeder go through Work Items' port, set-up's baseline list for such writers is empty, and reordering and seeding behave as before, in one transaction with the retry.
```

#### Promises

P1

P5

#### Depends on

None.

#### Slice work

S

```text
One port, two writers move to Work Items
```

##### Rework

None.

### S2

```text
The demo's blocked history is written by Work Items, still before the snapshots, and the Team repository no longer deletes Feature work itself; deleting a Team still leaves no Feature work behind. The writer list shrinks by three entries.
```

#### Promises

P2

P5

#### Depends on

None.

#### Slice work

S

```text
Demo blocked history written by Work Items; Team delete left to the cascade
```

##### Rework

None.

### S3

```text
Every test puts a unit on its connection through one helper; the full suite gives the same results as before and no production file changed.
```

#### Promises

P3

P5

#### Depends on

None.

#### Slice work

M

```text
Tests only, scripted rename of about 245 files, no behaviour change
```

##### Rework

None.

### S4

```text
The listed inner readers take the connection or its id as a parameter, the entry points hand it down, the behaviour tests are unchanged, and the counting tests show no extra connection read per row or item.
```

#### Promises

P4

P5

#### Depends on

S3

#### Slice work

M

```text
Inner readers take the connection as a parameter
```

##### Rework

None.

### S5

```text
A Feature's child item list shows each item's estimate when its Team inherits the estimation field from the connection, equal to the Team's own metrics; items of a Team with its own field or with none show what they show today, and no connection read happens per row.
```

#### Promises

P6

#### Depends on

None.

#### Slice work

S

```text
A Feature's child items show the estimate the Team's metrics show
```

##### Rework

None.
