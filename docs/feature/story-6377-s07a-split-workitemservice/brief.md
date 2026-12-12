# Product brief: story\-6377\-s07a\-split\-workitemservice

## Request

```text
Story #6377 S07a: split WorkItemService along its use cases (improvement, behaviour-free; design in docs/feature/story-6377-s07a-split-workitemservice/feature-delta.md, accepted by the maintainer 2026-12-12)
```

## Work

L

```text
The Work Item and Feature refresh runs through small use-case classes with at most six constructor parameters each, no S107 suppression and one sole writer per transition table, with sync outcomes and published events unchanged, so Epic 6455 A3 lands in one class per concern
```

### Rework

None.

## Promises

### P1

Outcome

```text
A Team refresh and a Portfolio refresh behave exactly as before the split: the same sync outcomes, the same saved Work Items, Features and state transitions, the same remaining work and default sizes, and the same published domain events in the same order; the existing tests stay green unmodified apart from construction sites and file moves.
```

#### Amendment

None.

### P2

Outcome

```text
WorkItemService and IWorkItemService no longer exist: the Team refresh runs through ITeamWorkItemRefresh and the Portfolio refresh through IPortfolioFeatureRefresh, carried by use-case classes that each take at most six constructor parameters, and Work Items carries no S107 suppression (the inline list of production files with an S107 suppression loses exactly the Work Items file: 20 to 19 at the re-count of 2026-12-12).
```

#### Amendment

```text
Maintainer decision 2026-12-12 (feature-delta.md, Q7): add an inline list of the production S107 files in slice 4; continuous-improvement.md: every number in a brief is re-measured against today's code at pick-up
```

```text
The A2 re-count found 20 production files with an S107 suppression today, not 19 (RefinementViewQuery.cs was added after DESIGN); the promise is unchanged: exactly the Work Items file leaves the list
```

### P3

Outcome

```text
The architecture rules say the new shape and are never loosened: one sole writer of Work Item transitions and one of Feature transitions, the successor classes form an acyclic graph from the two ports down, and every rule list that named WorkItemService names its successor instead, with no old key left behind.
```

#### Amendment

None.

### P4

Outcome

```text
The three connector-capability oracle files sit together in the Tracker integration test folder with no assertion changed, and ADR-270 and ARCHITECTURE.md describe the split shape.
```

#### Amendment

None.

## Scope

None.

```text
Removing the PercentileCalculator edge (a new Flow metrics contract member) stays with Epic 6474 slice 10; this Story only re-keys it.
```

```text
Log message wording ("for Project ...") is unchanged; renaming it would be a behaviour change.
```

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
The remaining-work pass and its default-size guess run in their own classes (RemainingWorkRefresh, DefaultFeatureSize, PortfoliosFedByTeam), still called from WorkItemService; the two Flow metrics edges are re-keyed to DefaultFeatureSize.
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

M

```text
The remaining-work pass and its two caches leave WorkItemService
```

##### Rework

None.

### S2

```text
The Portfolio Feature half runs in its own classes (PortfolioFeatureRefresh, FeatureSync, FeatureDownload, FeatureTransitionWriter, FeatureBlockedEvents, StoredFeatureUpdate, ParentFeatureRefresh), with ParentPlacement and RefreshFindingsReporter shared by both halves; FeatureTransitionWriter is the sole writer of Feature transitions.
```

#### Promises

P1

P3

#### Depends on

S1

#### Slice work

L

```text
The Portfolio Feature half leaves WorkItemService
```

##### Rework

None.

### S3

```text
The Team Work Item half runs in its own classes (TeamWorkItemRefresh, TeamItemSync, TeamItemDownload, WorkItemTransitionWriter, WorkItemRefreshEvents); WorkItemTransitionWriter is the sole writer of Work Item transitions.
```

#### Promises

P1

P3

#### Depends on

S2

#### Slice work

L

```text
The Team Work Item half leaves WorkItemService
```

##### Rework

None.

### S4

```text
Callers use the two ports, WorkItemService and IWorkItemService are deleted with their S107 suppression, the test files follow the classes, and the rules pin at most six constructor parameters, the acyclic graph and the shrunk S107 list.
```

#### Promises

P1

P2

P3

#### Depends on

S3

#### Slice work

M

```text
WorkItemService is gone and the shape is ratcheted
```

##### Rework

None.

### S5

```text
The three connector-capability oracle files sit in one Tracker integration test folder, and ADR-270 and ARCHITECTURE.md describe the split.
```

#### Promises

P4

#### Depends on

S4

#### Slice work

S

```text
The capability oracles and the architecture docs follow the split
```

##### Rework

None.
