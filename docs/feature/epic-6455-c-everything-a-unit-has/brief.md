# Product brief: epic\-6455\-c\-everything\-a\-unit\-has

## Request

```text
Epic 6455, feature C (everything a unit has), Stories 6853 (C1), 6854 (C2), 6855 (C3), 6856 (C4), 6857 (C5): a unit on any level above the Teams has today's Metrics tab with its history, in its own level's words (W7, W1 Ranking DL34/DL40, Overview count column DL41, size note words); Access and Reports tabs on every level with the roles Viewer and Admin and the switch 'Everyone signed in can view everything' (DL23, DL42, DL43, W6, W11, W12); Deliveries chosen by hand on every level with date, Cannot-forecast reasons and history (DL24, W5); Deliveries by rule and from the tracker on every level (C4); the top level can be removed while empty, and a lapsed Premium freezes the units above level 2 with a notice (DL25, DL26, DL44).
```

## Work

L

```text
Every unit, on any level, has everything a unit has today: metrics, roles, reports and Deliveries, named in its own level's words
```

### Rework

None.

## Promises

### P1

Outcome

```text
A person opens a unit on any level above the Teams and finds today's Metrics tab, with the same widgets and states and its history. On level 3 and up, Size counts the items one level below, titled with that level's word ("Size (Epics)"). Every metric, chip and title names the unit's own items in the organization's words (no "Portfolio & Features", no level-2 word on a level-3 unit). The top-bar page reads "{level-2 plural} Ranking" (for example "Epics Ranking") and the search box says "Search". On the Overview, each upper level's table counts its own level's items in its own words ("3 Initiatives" on Strategies, "12 Epics" on Epics); the Teams table keeps the level-2 item word. The size note names the level's own words.
```

#### Amendment

None.

### P2

Outcome

```text
A person opens the Access and Reports tabs of a unit on any level above the Teams and they work as today: creating a report on a level-3 unit succeeds instead of failing. The group-rule and API-key pickers list units under their level. A role on a unit reaches neither the units below nor the units above, and a page never names a unit the reader cannot open. The Access tab offers the roles "Viewer" and "Admin" on every level, the Teams level included, with no unit word in the role name. The Settings → Access switch reads "Everyone signed in can view everything". The admin-team and admin-portfolio lists of the access summary are marked deprecated in the API description and the code, and stay for clients until the deprecated routes go.
```

#### Amendment

None.

### P3

Outcome

```text
A person adds a Delivery chosen by hand on a unit on any level above the Teams and saving it succeeds (today it fails on a level-3 unit). The Delivery shows a date and a chance blended from its items' forecasts; a Delivery without a date shows the "Cannot forecast" chip with every reason in its tooltip, in the organization's words, in the Deliveries tab too. Progress, burndown and burnup count the items one level below. A daily history of the Delivery is recorded, also for units higher up when their dates move.
```

#### Amendment

None.

### P4

Outcome

```text
A person sets up Deliveries by rule and Deliveries from the tracker (Release sources) on a unit on any level above the Teams, with today's screens, and they match and fill the unit's own items as they do on level 2.
```

#### Amendment

None.

### P5

Outcome

```text
An admin can remove the top level above the Teams while it holds no unit; a level that holds units is refused as today. When Premium lapses, level 2 keeps its one free unit and every unit higher up is frozen: readable and deletable, but it cannot be changed or refreshed; its date may still move as the items below it refresh. The empty top level stays removable and no level can be added. Settings → Structure & terms shows a notice that says why the units above level 2 are frozen.
```

#### Amendment

None.

## Scope

```text
P1: metrics, history and the organization's words on every upper unit (Story 6853)
```

```text
P2: Access and Reports tabs, roles Viewer and Admin, and the view-everything switch on every level (Story 6854)
```

```text
P3: Deliveries chosen by hand on every level, with date, Cannot-forecast reasons and daily history (Story 6855)
```

```text
P4: Deliveries by rule and from the tracker on every level (Story 6856)
```

```text
P5: remove the empty top level; lapsed Premium freezes units above level 2, with a notice (Story 6857)
```

```text
Write-back of level-3 dates to the tracker: Epic 6349.
```

```text
Per-level parent sources on the connection: Epic 6349.
```

```text
Clients (CLI and MCP) and the tracker-specific slices: feature D.
```

```text
Renaming the remaining Team and Portfolio code that no slice of this feature touches: the Epic wrap-up list.
```

## Decisions

```text
DL13: there are only leaf units (Teams) and upper units (every other level); nothing branches on a level number or id, except a rule tied to the place right above the Teams, asked by position.
```

#### Status

Confirmed


```text
DL14: Portfolio and Team are old code names; whatever a slice touches is renamed to leaf unit or upper unit in its own refactor commit and checked for a two-level assumption; user-facing words stay the Terminology terms.
```

#### Status

Confirmed


```text
DL22: an upper unit's Metrics tab is today's Portfolio Metrics tab with the same widgets and states; on level 3 and up Size counts the items one level below, titled with that level's word.
```

#### Status

Confirmed


```text
DL23: Access and Reports tabs as today on every upper unit; pickers list units under their level; a role reaches no unit below or above; a page never names a unit the reader cannot open; the admin-team and admin-portfolio summary lists are marked deprecated.
```

#### Status

Confirmed


```text
DL24: a Delivery without a date shows the Cannot-forecast chip with its reasons in the tooltip, in the Deliveries tab too; Deliveries by rule and from the tracker need nothing new, today's screens work on any level.
```

#### Status

Confirmed


```text
DL25: only the top level above the Teams can be removed, and only while it holds no unit.
```

#### Status

Confirmed


```text
DL26: when Premium lapses, level 2 keeps its one free unit; every unit higher up stays readable and deletable but cannot be changed or refreshed; the level stays, is removable when empty, and no level can be added; a frozen unit's date may still move.
```

#### Status

Confirmed


```text
DL27 as amended by DL45: C1, C2 and C3 thorough (opus crafts, sonnet reviews); C4 and C5 standard (sonnet crafts, haiku reviews)
```

#### Status

Confirmed


```text
DL40: the top-bar page named after the level-2 items becomes '{level-2 plural} Ranking', in the organization's words.
```

#### Status

Confirmed


```text
DL41: on the Overview each upper level's table counts its own level's items in its own words; the Teams table keeps the level-2 item word.
```

#### Status

Confirmed


```text
DL42: a unit's Access tab offers the roles 'Viewer' and 'Admin' on every level, the Teams level included, with no unit word in the role name.
```

#### Status

Confirmed


```text
DL43: the Settings → Access switch reads 'Everyone signed in can view everything'.
```

#### Status

Confirmed


```text
DL44: DL26's freeze stands unchanged, plus a notice under Settings → Structure & terms saying why the units above level 2 are frozen.
```

#### Status

Confirmed


```text
DL45: C1 is thorough (opus crafts, sonnet reviews), as DL36 said; this amends DL27.
```

#### Status

Confirmed


```text
DL46: metrics snapshots that level-3 units recorded before C1 are stored under level 2 and are kept as they are, with no repair migration; from C1 on, snapshots carry the unit's own level.
```

#### Status

Confirmed


## Journey

```text
A person whose organization has a third level opens a unit above the Teams and finds metrics, access, reports and Deliveries as on level 2, each named in that level's own words.
```

```text
Not supplied.
```

## Slices

### S1

```text
Upper unit's metrics in its own words: a level-3 unit's Metrics tab shows today's widgets with its history, Size counts the items one level below titled with that level's word, every title and chip names its own items, the top bar reads '{level-2 plural} Ranking', the search box says 'Search', and each Overview table counts its own level's items.
```

#### Promises

P1

#### Depends on

None.

#### Slice work

None.

### S2

```text
Roles and reports on every level: on a level-3 unit the Access tab offers 'Viewer' and 'Admin', a report can be created, the pickers list units under their level, a role on one unit gives nothing on units below or above, and the Settings switch reads 'Everyone signed in can view everything'.
```

#### Promises

P2

#### Depends on

None.

#### Slice work

None.

### S3

```text
Deliveries by hand on every level: a Delivery of level-3 items saves, shows a blended date and chance or the 'Cannot forecast' chip with its reasons, counts progress on the items one level below, and records a daily history.
```

#### Promises

P3

#### Depends on

None.

#### Slice work

M

```text
Deliveries chosen by hand work on any level above the Teams, with a date or the reasons why there is none
```

##### Rework

None.

### S4

```text
Deliveries by rule and from the tracker on every level: on a level-3 unit a Delivery rule and a Release source fill the Delivery with the unit's own matching items through today's screens.
```

#### Promises

P4

#### Depends on

None.

#### Slice work

None.

### S5

```text
Remove the empty top level, and a lapsed Premium freezes the units above level 2: the empty top level is removed; without Premium a level-3 unit can be read and deleted but not changed or refreshed, no level can be added, and Settings → Structure & terms says why.
```

#### Promises

P5

#### Depends on

None.

#### Slice work

None.
