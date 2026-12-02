# Product brief: epic\-6474\-d\-connection\-mapping

## Request

```text
Epic 6474 feature D: slices 08, 08b, 09 and 11 of docs/feature/epic-6474-one-structure, as agreed in the slice walk-throughs of 2026-11-27 and 2026-12-02 (feature-delta.md, 'Slice walk-through at the start of DELIVER' and 'Feature D walk-through and AFK options'). Organization gets a 'Connection mapping' tab where a System Admin maps each connection's item types onto the levels and can copy the mapping from another connection of the same tracker kind; a Team or Portfolio ticks its types from what its connection maps to its level; the first-run set-up shows the two levels and offers Teams only. Slice 14 (the clients) runs as its own nwdes feature in the lighthouse-clients repository.
```

## Work

L

```text
A System Admin says once, per connection, which tracker types count on each level, and every unit picks from that list instead of typing types again, so the structure of Epic 6474 is complete before Epic 6455 adds further levels.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Organization gets a 'Connection mapping' tab after 'Structure & terms', with one sub-tab per connection named after the connection's name, as on System → Connections. Per level a row of type chips with '+ Add type'. Adding says '{n} {Teams} on this connection could read it. None reads it until it is ticked.' and ticks it for no unit. Removing a chip that units read names the units that stop reading it, adds 'To move it to another level, {Teams} must tick it again there.', and changes nothing unless confirmed; confirmed, those units stop reading it and a unit left with none needs a type. A type on both levels carries a warning on each chip and one line under the rows: '{type} is on both levels. Lighthouse is not meant to be used this way: it often means a type is missing in your tracker. Each {Team}'s and {Portfolio}'s query decides which {type}s it reads.' Linear connections read 'Linear does not use types; nothing to map.' Loading: a lone spinner in the tab. Failure: 'Could not load the mapping.' with Try again, never an empty mapping. System Admins only, on any licence.
```

#### Amendment

```text
The maintainer, 2026-12-02, in the AFK session
```

```text
Most installations have one connection, and two connections to the same Jira site (the write-back case) would get the same host as tab name; the connection's own name is the word System → Connections already shows.
```

### P2

Outcome

```text
On a connection's sub-tab, 'Copy mapping from…' opens a dialog 'Copy mapping to {connection}' where a System Admin picks another connection of the same tracker kind (the button is hidden when none exists and Linear never has it). The dialog shows the result per level, the types removed, the units that stop reading a type and the units left with no type, before 'Copy mapping'. The copy replaces the target's mapping per level as a removal plus an add, in one go, with the two-level warning where a type lands on both levels. 'The mapping is already the same.' disables Copy when nothing would change. Loading: a lone spinner in the dialog. Failure: 'Could not copy. Try again.', the dialog stays open. System Admins only, any licence.
```

#### Amendment

None.

### P3

Outcome

```text
A Team's or Portfolio's settings and create wizard show the item types its connection maps to the unit's level as checkboxes ('From the {Team} level on this connection'), with the warning on a type that is on both levels; a unit can untick but never add a type, for anyone, System Admins included. Load from board ticks the board's types that are mapped and names the others ('Sub-task is not mapped on this connection. A System Admin can add it in Organization.'). Changing the connection keeps the types the new one maps on that level, names the dropped ones, and requires 'Pick at least one type.' with Save disabled when none is left. The connection field is picked and hidden when only one connection exists. Linear units read 'Item types are not used by Linear'. Loading shows read-only chips with a spinner; failure reads 'Could not load the types. Your selection is kept.'
```

#### Amendment

None.

### P4

Outcome

```text
The first-run set-up shows '{Teams} work on {Work Items}, which roll up into {Features} of {Portfolios}.' with 'Rename in Organization' only for System Admins with Premium, and asks 'Do you also group {Teams} into {Portfolios}?' with 'Yes, {Teams} and {Portfolios}' or '{Teams} only — you can add the level above later in Organization.' Teams only removes level 2, leaves out the Portfolio step and shortens the sentence to '{Teams} work on {Work Items}.' The choice shows only while no Portfolio exists. When the levels cannot be loaded, the steps show without the sentence and the choice.
```

#### Amendment

None.

## Scope

None.

```text
The clients' commands for levels and the mapping (slice 14, Story 6496): its own nwdes feature in the lighthouse-clients repository. A third level and adding levels beyond level 2 (Epic 6455). Templates and the guided set-up (Epic 6475). The per-level Data Freshness values moving off Refresh & ordering (Epic 6476 or 6455). A per-mapping title marker for one type on two levels.
```

## Decisions

```text
Maintainer, 2026-11-27: the sketches of slices 08, 09 and 11 as recorded in the walk-through; M4 stands (no Add in unit forms, for anyone); renaming levels stays Premium, so 'Rename in Organization' in the set-up shows only for System Admins with Premium; the first-run Teams-only choice moved from slice 15 to slice 11; Copy mapping from… is its own slice 08b.
```

#### Status

Confirmed


```text
Maintainer, 2026-12-02: slice 08b is a 'Copy mapping from…' button above the level rows opening a preview dialog; only a connection of the same tracker kind can be the source; the copy replaces the target's mapping.
```

#### Status

Confirmed


```text
Maintainer, 2026-11-27: a type may sit on several levels of one connection, with a non-blocking warning; each unit's query separates the items.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
A System Admin maps each connection's item types onto the levels on Organization, Connection mapping (slice 08, Story 6490).
```

#### Promises

P1

#### Depends on

None.

#### Slice work

M

```text
What counts on each level is said once per connection.
```

##### Rework

None.

### S2

```text
A System Admin copies the type mapping of one connection onto another of the same tracker kind after a preview (slice 08b, Story 6708).
```

#### Promises

P2

#### Depends on

S1

#### Slice work

M

```text
A second connection to the same tracker gets its mapping in one step.
```

##### Rework

None.

### S3

```text
A Team or Portfolio ticks its item types from what its connection maps to its level (slice 09, Story 6491).
```

#### Promises

P3

#### Depends on

S1

#### Slice work

M

```text
Units pick types instead of typing them.
```

##### Rework

None.

### S4

```text
The first-run set-up names the two levels and offers Teams only (slice 11, Story 6493).
```

#### Promises

P4

#### Depends on

None.

#### Slice work

M

```text
A first admin sees the structure before setting it up.
```

##### Rework

None.
