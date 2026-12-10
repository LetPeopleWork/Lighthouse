# Product brief: story\-6384\-s10c\-connection\-by\-id

## Request

```text
Story 6384 S10 feature C: a Team or Portfolio refers to its tracker connection by id only; a unit on its connection is handed to the connectors and answers inherited settings, as cut in docs/feature/story-6384-s10-data-ownership/design/feature-b-recut.md (C1 to C3)
```

## Work

M

```text
No Team or Portfolio holds its connection, so a missing connection is a compile error instead of a silent missing setting, and two entries leave the list of navigations into another context
```

### Rework

None.

## Promises

### P1

Outcome

```text
The Lighthouse maintainer and the CI build can rely on a Team or a Portfolio knowing its tracker connection by id only: the navigation from a unit to its connection is gone, the two entries leave the list of navigations into another context, and entry points (the Team, Portfolio and forecast updaters and the settings routes) read the connection by id once and hand it down.
```

#### Amendment

None.

### P2

Outcome

```text
The five trackers (Jira, Azure DevOps, Linear, ServiceNow, CSV) and the refresh of a Team, a Portfolio and the forecast fetch and behave exactly as today: the connectors receive the unit together with its connection, and the connection handed to a refresh is the tracked one from the same scope, so what the Jira refresh adds to it is still saved.
```

#### Amendment

```text
Host coordinator correction, 2026-12-10
```

```text
The fifth tracker is CSV, not GitHub; GitHub only serves release checks.
```

### P3

Outcome

```text
An inherited setting (estimation, parent sources, size field and so on) is answered the same everywhere: a unit on its connection answers it, keeping the unit's own value and the choice own or inherited, and connectors still do not know that defaults exist. Forgetting the connection is a compile error, never a silent no setting. Maintainer decision M1 option a, 2026-12-10: the unit alone no longer answers, so ADR-241 rule 4 is amended.
```

#### Amendment

None.

### P4

Outcome

```text
Saving a connection still refreshes exactly the units whose fetch it changes: the before and after comparison reads the connection as stored, untracked, so an edited connection is never handed back as both the before and the after.
```

#### Amendment

None.

### P5

Outcome

```text
Reads do not grow per row or per item. Unit and connection reads per round, from the re-cut: Team refresh 36+4N before, 13+N after (at most one read per connection for a Feature default size); Portfolio refresh 36 to 13; forecast round 7 to 5 (one connection read); saving a Team or Portfolio settings 12 before, never more than 12 after; metrics page with estimates 4 to 5 (the estimate lookup runs once per row without a read per row); a Feature child items list reads at most once per distinct Team or connection, never one per item.
```

#### Amendment

```text
Host coordinator correction, 2026-12-10
```

```text
Since feature B the child-items route reads each distinct Team once, so the old row was out of date.
```

### P6

Outcome

```text
Everything a user or a client sees stays the same: no API route, DTO shape, response, E2E, snapshot value or event changes; no schema change (the pending-model-changes check stays green and unmodified on both providers), foreign keys and cascades unchanged; no rule or baseline list is loosened.
```

#### Amendment

None.

## Scope

```text
Re-cut slices C1 to C3 of Story 6384 S10: connectors and the refresh take a unit on its connection (C1), inherited settings are answered by it (C2), and the Team and Portfolio navigation to their connection goes, entry points reading the connection by id (C3). Persona: the Lighthouse maintainer and the CI build; no end-user change.
```

```text
Other navigations stay: WorkItem.Team, Feature.Portfolios, LeafCapacity.Team and DefaultSizeGuess.Portfolio wait for Epic 6455; Delivery.Features and Delivery.Portfolio go to Story 6785. Also out: any schema change, migration, API route, DTO shape or response change, change to foreign keys or cascades, new domain event, any layering of settings (Epic 6349), and the demo or UI surfaces.
```

## Decisions

```text
Maintainer 2026-12-10, M1 option a: a unit together with its connection answers inherited settings (new small value, Team on its connection and Portfolio on its connection); ADR-241 rule 4 is amended in C2. Source: design/feature-b-recut.md and the maintainer decisions in feature-delta.md.
```

#### Status

Confirmed


```text
Design (closed, re-cut 2026-12-10): a connector gets the connection as one value, the unit on its connection, not by looking it up itself and not as a second parameter everywhere; the by-id read sits at the entry points only, never in the inner services.
```

#### Status

Confirmed


```text
Order: C1 before C2 (in C1 the new value passes a settings question to the unit, so there is one computation, then C2 moves it); C3 after C2, so no reader left on the unit would answer no setting unseen. Feature B is delivered, including the M2 fix of child-item estimates.
```

#### Status

Confirmed


```text
Rigor thorough for all three slices (maintainer 2026-12-05). No schema change: the mapping states one connection, many units, no navigation, foreign key WorkTrackingSystemConnectionId, cascade delete, as today by convention.
```

#### Status

Confirmed


```text
Lens of Epic 6455 and Epic 6349: the new value is what Epic 6349 will change instead of 97 readers; nothing is invested in what Epic 6455 deletes.
```

#### Status

Confirmed


## Journey

```text
The maintainer or the CI build changes how a unit reaches its connection, and the compiler names every reader that still depends on the old way
```

```text
not supplied
```

## Slices

### S1

```text
C1: connectors and the refresh of a Team, a Portfolio and the forecast take the unit on its connection through the real refresh entry; all five trackers fetch the same and the unit still answers settings, so there is one computation. Observed by the connector and refresh behaviour tests staying green and a counting test on Team refresh reads.
```

#### Promises

P2

P3

P5

P6

#### Depends on

None.

#### Slice work

M

```text
No Team or Portfolio holds its connection, so a missing connection is a compile error instead of a silent missing setting, and two entries leave the list of navigations into another context
```

##### Rework

None.

### S2

```text
C2: inherited settings are answered by the unit on its connection and the unit no longer answers them. Observed by the settings, metrics and estimate behaviour tests giving the same answers, a missing connection being a compile error naming the reader, and one estimate lookup per row on the metrics page.
```

#### Promises

P3

P5

P6

#### Depends on

S1

#### Slice work

M

```text
No Team or Portfolio holds its connection, so a missing connection is a compile error instead of a silent missing setting, and two entries leave the list of navigations into another context
```

##### Rework

None.

### S3

```text
C3: the navigation from Team and Portfolio to their connection goes and entry points read the connection by id. Observed by the navigation rule no longer listing the two entries, saving a connection still refreshing exactly the affected units, the pending-model-changes check green and unmodified on both providers, and the forecast and settings-save read counts.
```

#### Promises

P1

P4

P5

P6

#### Depends on

S2

#### Slice work

M

```text
No Team or Portfolio holds its connection, so a missing connection is a compile error instead of a silent missing setting, and two entries leave the list of navigations into another context
```

##### Rework

None.
