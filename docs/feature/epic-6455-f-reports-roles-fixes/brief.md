# Product brief: epic\-6455\-f\-reports\-roles\-fixes

## Request

```text
Fix the reports, roles and Delivery holes found on a level-3 unit (W17-W23): a report owner carries its level so a level-3 unit's report opens and is listed (W17, W18); the bulk report owner step has one group per level (DL62); the unit Access notice says 'access to everything' (DL63); the Delivery Work Items grid uses the level's own items word, blends the per-item chance from the items below, and has no Team column on any level (W21, W22, DL68).
```

## Work

M

```text
A level-3 unit's reports, report creation, Access notice and Delivery grid work and read as they do on levels 1 and 2.
```

### Rework

None.

## Promises

### P1

Outcome

```text
On a level-3 unit, a user opens a report from the unit's reports and sees that report, not 'This portfolio is unavailable'. Every report link and report call names the unit by its level and number, so it never lands on a level-2 Portfolio with the same number.
```

#### Amendment

None.

### P2

Outcome

```text
A user sees a level-3 unit's report listed on the all-reports page, as they see a report of a Team or a Portfolio.
```

#### Amendment

None.

### P3

Outcome

```text
In Create reports, a user picks owners in one group per level, top level first. Each group is headed by the level's plural word and has its own Select all. The footer reads 'Only the units you are Admin of are listed.' and the ceiling reads 'Pick at most 50.'
```

#### Amendment

None.

### P4

Outcome

```text
On a unit's Access tab, the user reads 'Also reachable through access to everything', 'Checking access to everything...' while it checks, and 'Could not check access to everything. More people may reach this {unit} than listed below. Reload the page to try again.' when the check fails, where {unit} is the unit's level singular word.
```

#### Amendment

None.

### P5

Outcome

```text
On a Delivery of any level, the Work Items grid and its header use the level's own items word (no 'Epic Name', 'Search Epics', 'Hide Completed Epics', '2 Epics (6 Work Items)', 'All Epics by ...' on a level-3 Delivery), and the count in brackets counts the items one level below, not Work Items.
```

#### Amendment

None.

### P6

Outcome

```text
On a Delivery, the per-item chance of an item above the Teams is blended from the items below, like its dates, so an item whose blended dates run past the Delivery date no longer shows 100 %.
```

#### Amendment

None.

### P7

Outcome

```text
The Delivery Work Items grid has no Team column on any level, level 2 included.
```

#### Amendment

None.

### P8

Scenario

```text
A level-3 unit's report opens
```

```text
a level-3 unit with number 8 that owns report 14, and a level-2 Portfolio with number 8 that does not own it
```

```text
the user opens report 14 from the level-3 unit's reports
```

```text
the report of the level-3 unit is shown and the page does not say 'This portfolio is unavailable'
```

#### Amendment

None.

### P9

Scenario

```text
A level-3 unit's report is on the all-reports page
```

```text
a level-3 unit that owns a report the user can read
```

```text
the user opens the all-reports page
```

```text
that report is listed with its level-3 owner
```

#### Amendment

None.

### P10

Scenario

```text
Owners are grouped by level when creating reports
```

```text
a user who is Admin of units on levels 3, 2 and the Teams level
```

```text
the user reaches the owner step of Create reports
```

```text
the user sees three groups, top level first, each headed by its level's plural word with its own Select all, the footer 'Only the units you are Admin of are listed.' and the ceiling 'Pick at most 50.'
```

#### Amendment

None.

### P11

Scenario

```text
Access notice speaks of access to everything
```

```text
a unit whose system-wide access check has failed
```

```text
the user opens the unit's Access tab
```

```text
the notice reads 'Could not check access to everything. More people may reach this {unit} than listed below. Reload the page to try again.' with the unit's level singular word for {unit}
```

#### Amendment

None.

### P12

Scenario

```text
A level-3 Delivery grid speaks its level's word
```

```text
a level-3 Delivery with 2 level-2 items that hold 6 Work Items between them
```

```text
the user opens the Delivery's Work Items grid
```

```text
the grid, its search, its hide-completed switch and its header use the level-3 level's own items word, the count reads 2 items with the items one level below counted in brackets, and no column is named Team
```

#### Amendment

None.

### P13

Scenario

```text
A level-3 item's chance follows the items below it
```

```text
a level-3 Delivery whose item above the Teams has blended dates that run past the Delivery date
```

```text
the user opens the Delivery's Work Items grid
```

```text
that item's chance is blended from the items below it and is not 100 %
```

#### Amendment

None.

## Scope

```text
Reports on a unit of any level: opening a report, report links and report calls by the owner's level and number, and the all-reports page listing it (W17, W18), including a sweep of the remaining owner paths built from the owner kind alone and one level-3 report path in the end-to-end tests.
```

```text
The owner step of Create reports: one group per level (DL62).
```

```text
The wording of the unit Access notice (DL63).
```

```text
The Delivery Work Items grid on any level: the level's own items word and count, the blended per-item chance of an item above the Teams, and no Team column on any level (W21, W22, DL68).
```

```text
DL66's contract step (drop the old Team/Portfolio owner columns and the deprecated ownerKind and admin-list wire fields) is post-release, collected at the Epic 6455 finalize.
```

```text
Feature D of Epic 6455.
```

```text
The clients: CLI and MCP stay on Teams and Portfolios (DD29).
```

```text
No usage-data event: N/A, because these are bug fixes and add no new capability.
```

```text
No new UI surface: the reports tab, the Create reports dialog, the Access tab and the Delivery grid stay where they are.
```

## Decisions

```text
Report owner carries its level (W17, DL66): a level-3 unit's report opened /levels/2/units/8/reports/14 and said 'This portfolio is unavailable' because the frontend built report paths and API calls from the owner kind only. Every report path and call uses the owner's (level, number). The frontend stops reading ownerKind now; the wire field stays, deprecated.
```

#### Status

Confirmed


```text
Reproduce the all-reports root cause first (W18): a level-3 report is missing from the all-reports page. Its root cause is reproduced first, inside F1, before the fix. Lead to check: the report listing's owners did not list a level-3 unit in the service-port harness with the structure-not-built stub; check how readable owners and unit names are read for level-3 units.
```

#### Status

Confirmed


```text
Owner step one group per level (DL62, W19): the bulk Create reports owner step has one group per level, top level first; each heading is the level's plural word with its own Select all; footer 'Only the units you are Admin of are listed.'; ceiling 'Pick at most 50.'
```

#### Status

Confirmed


```text
Access notice says access to everything (DL63, W20): 'Also reachable through access to everything' / 'Checking access to everything...' / 'Could not check access to everything. More people may reach this {unit} than listed below. Reload the page to try again.' where {unit} is the unit's level singular word.
```

#### Status

Confirmed


```text
Delivery grid uses level's items word (W21): a level-3 Delivery's Work Items grid and header use the level's own items word, not 'Epic Name', 'Search Epics', 'Hide Completed Epics', '2 Epics (6 Work Items)', 'All Epics by ...'; the count in brackets counts the items one level below, not Work Items.
```

#### Status

Confirmed


```text
Per-item chance blended from items below (W22): the per-item chance of an item above the Teams is blended from the items below, like its dates; today it reads 100 % from the item's own empty Work Items.
```

#### Status

Confirmed


```text
No Team column on any level (DL68, W23): the Team column is removed from the Delivery Work Items grid on every level, level 2 included; the Progress cell already names the units that hold the children.
```

#### Status

Confirmed


```text
Sweep and one level-3 E2E report path (DL64, DL67): a sweep of kind-based owner paths runs first, inside F1; one level-3 report path is added to the end-to-end tests; no release from main until this fix is in (the maintainer's call; noted, not enforced).
```

#### Status

Confirmed


```text
Four slices, each shippable alone (DL69): F1 report owner carries its level (W17, W18, the sweep, the E2E path); F2 owner step per level (DL62); F3 Access notice wording (DL63); F4 the Delivery grid on any level (W21, W22, DL68); in this order; rigor thorough.
```

#### Status

Confirmed


```text
No level-number branch (DL13): only leaf units (Teams level) and upper units; level 2 and level 10 look and behave the same; position-tied rules go through the level position, never a level id.
```

#### Status

Confirmed


```text
DL70 (maintainer 2026-12-19): F1 adds level-aware report routes /levels/{level}/units/{n}/reports and /levels/{level}/units/{n}/reports/{reportId}/notes; the app uses only these. The /teams and /portfolios report and notes routes stay unchanged and deprecated, so the CLI and MCP keep working; they go in the later contract step (DL66).
```

#### Status

Confirmed


```text
DL71 (maintainer 2026-12-19): the Reports page list and the bulk result list show no leaf/upper owner icon; OwnerRoleIcon is deleted; the level word says what the owner is.
```

#### Status

Confirmed


```text
DL72 (maintainer 2026-12-19): the Delivery's stored per-item list (daily metric snapshot and archive closure record, feeding the chance-over-time history and the archived Delivery's item list) includes every item of the Delivery on any level, level 2 to level x, with the same chance the grid shows (for an item above the Teams, blended from the items below). Generic over levels; no level-number branch.
```

#### Status

Confirmed


## Journey

```text
A user opens a level-3 unit's reports tab and opens one of its reports; the report shows.
```

```text
Not supplied.
```

```text
The user opens the all-reports page and finds the level-3 unit's report listed.
```

```text
Not supplied.
```

```text
An Admin creates reports in bulk and picks owners from one group per level, top level first.
```

```text
Not supplied.
```

```text
The user opens a unit's Access tab and reads that the unit is also reachable through access to everything.
```

```text
Not supplied.
```

```text
The user opens a level-3 Delivery's Work Items grid and reads its items in the level's own word, with a chance per item that follows the items below and no Team column.
```

```text
Not supplied.
```

## Slices

### S1

```text
F1 Report owner carries its level: on a level-3 unit a report opens from the unit's reports (not 'This portfolio is unavailable'), every report link and call names the owner's level and number, and the all-reports page lists it; the all-reports root cause is reproduced first, kind-only owner paths are swept, and one level-3 report path runs end to end.
```

#### Promises

P1

P2

P8

P9

#### Depends on

None.

#### Slice work

M

```text
A level-3 unit's reports open and are listed, as on levels 1 and 2.
```

##### Rework

None.

### S2

```text
F2 Owner step per level: the Create reports owner step shows one group per level, top level first, each headed by the level's plural word with its own Select all, the footer 'Only the units you are Admin of are listed.' and the ceiling 'Pick at most 50.'
```

#### Promises

P3

P10

#### Depends on

None.

#### Slice work

S

```text
An Admin picks report owners on every level, each under its own level.
```

##### Rework

None.

### S3

```text
F3 Access notice wording: a unit's Access tab reads 'Also reachable through access to everything', 'Checking access to everything...' while it checks, and the could-not-check message naming the unit's level singular word.
```

#### Promises

P4

P11

#### Depends on

None.

#### Slice work

S

```text
The Access notice reads right on a unit of any level.
```

##### Rework

None.

### S4

```text
F4 Delivery grid on any level: a level-3 Delivery's Work Items grid and header use the level's own items word with the items one level below counted in brackets, an item above the Teams shows a chance blended from the items below, and no level has a Team column.
```

#### Promises

P5

P6

P7

P12

P13

#### Depends on

None.

#### Slice work

M

```text
A level-3 Delivery's grid reads and forecasts as on level 2.
```

##### Rework

None.
