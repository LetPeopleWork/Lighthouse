# Product brief: epic\-6455\-e\-every\-tracker\-and\-client

## Request

```text
Feature E of Epic 6455, every tracker: Story 6858 (D1) each connection offers only the levels it can fill (ServiceNow the Team level, Linear the first two levels, Jira, Azure DevOps and CSV every level), in Connection mapping and on a unit's create and edit form; Story 6859 (D2) a CSV file carries items of any level. Design and maintainer decisions DE1-DE7 in docs/feature/epic-6455-e-every-tracker-and-client/feature-delta.md.
```

## Work

M

```text
A System Admin is offered only the levels and connections that can work together, so no unit is set up on a level its tracker cannot fill; a CSV user can build any number of levels from one file.
```

### Rework

None.

## Promises

### P1

Outcome

```text
Organization > Connection mapping shows, for each connection, only the levels its tracker can fill: a ServiceNow connection the Team level only, a Linear connection the first two levels, a Jira, Azure DevOps or CSV connection every level. Adding, removing or copying item types on a level the connection cannot fill is refused with a reason that names the tracker and the highest level it fills. A new connection stores default types only on levels it can fill.
```

#### Amendment

None.

### P2

Outcome

```text
Mapping rows already stored on a level a connection cannot fill are deleted silently, at start-up and after a level is added or removed. Adding a level stays allowed when no connection can fill it.
```

#### Amendment

None.

### P3

Outcome

```text
The create form of a unit on a level, and the connection picker of a unit's edit form, list only the connections that can fill that level; the server refuses a create or a connection change to a connection that cannot fill the unit's level. When no connection can fill the level, the form says so, names what the configured trackers fill and points to Settings > Connections. When the connection list cannot be loaded, the form shows 'Could not load the connections. Reload the page to try again.' instead of an empty list.
```

#### Amendment

None.

### P4

Outcome

```text
A CSV file carries items of any level: a unit on any level above the Teams reads the rows whose type its level maps, each row names its parent through the Parent Reference Id column, and the items of the level below roll up into their parent on every level. The CSV documentation explains this for any number of levels, in the configured terms.
```

#### Amendment

None.

## Scope

None.

```text
Story 6860 (E4, the client check) is already closed: the clients answer on levels 1 and 2, no change needed. The 'not set up yet' marker for a level no connection maps is Epic 6349 (#6750). Write-back above level 2 is Epic 6349 (DD27).
```

## Decisions

```text
DL28 (maintainer): Linear stays at two levels, ServiceNow at one; connectors declare the levels they fill (ServiceNow 1, Linear 2, Jira, ADO and CSV any).
```

#### Status

Confirmed


```text
DL29 (maintainer): adding a level stays allowed when no connection can fill it; no blocking.
```

#### Status

Confirmed


```text
DL30 (maintainer): mappings already stored on levels a connection cannot fill are deleted silently (no log line, no upgrade note).
```

#### Status

Confirmed


```text
DE1 (maintainer 2026-12-19): sketches K1-K3 in feature-delta.md section 4 accepted as sketched; K4 (edit form picker) has no '(cannot fill this level)' marker.
```

#### Status

Confirmed


```text
DE2 (maintainer): a unit already on a level its connection cannot fill is not a use case (levels above 2 are not released yet): no handling, no marker, no test.
```

#### Status

Confirmed


```text
DE3 (maintainer): level-3 reports labelled Portfolio in the clients stay until Epic 6749; no client or backend change.
```

#### Status

Confirmed


```text
DE4 (maintainer): when the connection list fails to load, the create form shows the existing wizard error alert 'Could not load the connections. Reload the page to try again.'
```

#### Status

Confirmed


```text
DE5 (maintainer): rigor E1 thorough (opus crafts, sonnet reviews); E2 and E3 standard (sonnet crafts, haiku reviews).
```

#### Status

Confirmed


```text
DE6 (maintainer): no CI test-timings costs for the host test classes; skip that step.
```

#### Status

Confirmed


```text
DL13 (maintainer, standing): no code, screen or test branches on a level number or id; a rule tied to a place asks through LevelPosition. A level travels on the wire as its plain place number (DO5).
```

#### Status

Confirmed


```text
DEVOPS: no usage-data event (narrows choices, adds no action); no EF migration; the sweep is an idempotent start-up step.
```

#### Status

Confirmed


## Journey

None.

## Slices

### S1

```text
E1 (#6858): Connection mapping shows only the levels a connection can fill; add, remove and copy on another level are refused with a clear reason; a new connection stores defaults only on levels it fills; stored rows on unfillable levels are deleted at start-up and after a level is added or removed
```

#### Promises

P1

P2

#### Depends on

None.

#### Slice work

None.

### S2

```text
E2 (#6858): the create form and a unit's connection picker list only connections that can fill its level; the server refuses the rest; an empty list says why; a failed load says so
```

#### Promises

P3

#### Depends on

None.

#### Slice work

None.

### S3

```text
E3 (#6859): a level-3 CSV unit reads its rows and its children roll up; csv.md explains levels
```

#### Promises

P4

#### Depends on

None.

#### Slice work

None.
