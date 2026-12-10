# Product brief: story\-6395\-s13b\-units\-by\-id\-in\-loads

## Request

```text
Story #6395 S13 feature B: Work Items' loads refer to units by id. FeatureWork holds the leaf unit id only (FeatureWork.Team and the Feature.Teams computed from it go; names come through IUnitReader), and Portfolio.Features goes (one-sided many-to-many, join table unchanged; readers ask Work Items' FeaturesOfPortfolio and Portfolio's rules over its Features move to Work Items), per the DESIGN record docs/feature/story-6395-s13-aggregate-boundaries-in-persistence/feature-delta.md (nwdes feature B, rows B1-B5).
```

## Work

L

```text
Loading a Feature or a Portfolio no longer drags in the Team or Feature graphs on the other side of a context boundary, so Work Items and Organisation own their rows alone; the edges B removes leave S10's navigations-into-another-context list.
```

### Rework

None.

## Promises

### P1

Outcome

```text
The Lighthouse maintainer and the CI build can rely on this: a Feature's work holds only the id of the leaf unit it is assigned to, and unit names come through IUnitReader, so loading a Feature no longer loads the Team on the other side of the Work Items and Organisation boundary.
```

#### Amendment

None.

### P2

Outcome

```text
The maintainer and the CI build can rely on this: a Portfolio no longer holds its Features. Readers ask Work Items for the Features of a Portfolio, and the rules Portfolio keeps over its Features live in Work Items, so loading a Portfolio no longer loads the Feature graph.
```

#### Amendment

None.

### P3

Scenario

```text
Nothing a user sees or the database stores changes
```

```text
the existing API, DTO, E2E, snapshot and event tests and NoPendingModelChangesTest on both providers
```

```text
each slice of this feature is done
```

```text
they stay green unmodified apart from arrange edits and moved tests, no table, column, foreign key, cascade or join table column changes, and no architecture rule or list is loosened
```

#### Amendment

None.

### P4

Scenario

```text
The architecture tests show no navigation B removes
```

```text
the ratchet rule FeatureWorkHoldsTheLeafUnitIdArchUnitTest, a ratchet rule over the readers of Portfolio.Features, and S10's NoNavigationIntoAnotherContextsEntityArchUnitTest, each with an inline list compared both ways
```

```text
this feature is done
```

```text
the first two rules list no user, and the navigations-into-another-context list no longer holds Feature.Teams, FeatureWork.Team or Portfolio.Features
```

#### Amendment

```text
S10 #6384 feature A, design row S10-5 approved by the maintainer at the DESIGN hold of 2026-12-05 and shipped in e192295c5 (commit 47a7c05a3, 'a Team no longer reaches its Work Items'); S10 A's navigations-into-another-context rule (D7: one rule per law)
```

```text
Team.WorkItems no longer exists at HEAD 2426e5dfc, so no list can end with it; the edges B removes already sit on S10 A's NavigationsIntoAnotherContext list, which B shrinks instead of adding a second rule for the same law
```

### P5

Scenario

```text
The measured payoff for units is on record
```

```text
the KPI 13 baseline copy and its measurement method
```

```text
the last slice is done
```

```text
the after-run for the unit side and the Portfolio load is recorded in the KPI 13 measurements, and the catalogue entries for these two navigations are closed
```

#### Amendment

None.

## Scope

```text
FeatureWork holds the leaf unit id only; FeatureWork.Team and the Feature.Teams computed from it are removed, with the FeatureWork-to-Team includes at the 6 load sites; unit names come through IUnitReader.
```

```text
Portfolio.Features is removed (one-sided many-to-many, join table unchanged); readers ask Work Items' FeaturesOfPortfolio; Portfolio's rules over its Features move to Work Items.
```

```text
Ratchet rules FeatureWorkHoldsTheLeafUnitIdArchUnitTest and UnitsDoNotNavigateToTheirItemsArchUnitTest with inline lists compared both ways; the after-run for KPI 13 on the unit side and the Portfolio load; catalogue entries closed.
```

```text
Nothing user-visible changes: no API route, DTO shape, response, E2E, schema, foreign key, cascade, event or snapshot value changes, so no UI sketch or loading look is owed.
```

```text
Feature A's forecast work (ItemForecast, forecast navigations) is done and out of this feature.
```

```text
The other S10 navigation rows of D7 (WorkItem.Team, Feature.Portfolios, Delivery.Portfolio and the rest; Team.WorkItems is already gone, removed by S10 feature A) stay for the data-ownership Story (#6384 feature B); Delivery.Features stays for #6785; physical splits and schema changes are out.
```

## Decisions

```text
Design D7 (feature B rows), D8 (schema: expected none, decided by NoPendingModelChangesTest), D9 (arrange edits only) and the B1-B5 slice rows of the S13 feature-delta are binding; feature B is recorded and implemented, not redesigned.
```

#### Status

Confirmed


```text
Maintainer 2026-12-05: feature B runs whatever the measured payoff; KPI 13 targets: 0 forecast rows on a Feature load and Portfolio load, warm median at least 20 percent lower on those loads.
```

#### Status

Confirmed


```text
Maintainer 2026-12-05: rigor thorough for S2 (B2) and S4 (B4), standard for S1, S3, S5; S10 A (join tables pinned) shipped before B4, so removing Portfolio.Features renames no column.
```

#### Status

Confirmed


```text
Sizes (25 files on Feature.Teams, 26 on Portfolio.Features) are re-checked at the start; before the oracle of each removal slice (S2, S4) the architect removes the navigation in a scratch worktree and declares every file that breaks as a target. The architect may re-cut slices within 5.
```

#### Status

Proposed


```text
Where S10 A's cross-context navigation rule already lists a removed edge, B removes the entry from that list instead of adding its own rule (one rule per law).
```

#### Status

Confirmed


## Journey

```text
Maintainer reads a ratchet rule failure that names each remaining reader of FeatureWork.Team, then watches the list shrink to empty and the navigation disappear.
```

```text
not supplied
```

```text
Maintainer sees the same for Portfolio.Features: its readers leave, then the navigation disappears and leaves the navigations-into-another-context list.
```

```text
not supplied
```

## Slices

### S1

```text
The maintainer sees FeatureWorkHoldsTheLeafUnitIdArchUnitTest pass with an empty list of FeatureWork.Team and Feature.Teams users, and the existing API, DTO and reader tests green unchanged.
```

#### Promises

P1

P3

#### Depends on

None.

#### Slice work

M

```text
Every reader of the leaf unit uses its id and asks IUnitReader for names; the first rule's list is at its starting point and shrinks to empty.
```

##### Rework

None.

### S2

```text
The maintainer sees FeatureWork.Team and Feature.Teams gone, their includes dropped, NoPendingModelChangesTest green unmodified on both providers, and both off the navigations-into-another-context list, which fails if a navigation returns.
```

#### Promises

P1

P3

#### Depends on

S1

#### Slice work

L

```text
FeatureWork no longer navigates to Team; loads drop its includes.
```

##### Rework

None.

### S3

```text
The maintainer sees the new rule over the readers of Portfolio.Features pass with an empty list, readers asking Work Items' FeaturesOfPortfolio, and behaviour tests green unchanged.
```

#### Promises

P2

P3

#### Depends on

S2

#### Slice work

L

```text
Readers and rules over Portfolio.Features go through Work Items.
```

##### Rework

```text
1
```

```text
The KPI 13 after-run found two defects in how default-sized Features get their work: the refresh reads the Portfolio's whole Feature set and every Team again for each such Feature, and the involved Teams are taken in stored order instead of the order their work first appears in, so leftover items can go to another Team
```

### S4

```text
The maintainer sees Portfolio.Features gone, the join table and its pinned columns unchanged, NoPendingModelChangesTest green unmodified, and Portfolio.Features off the navigations-into-another-context list.
```

#### Promises

P2

P3

P4

#### Depends on

S3

#### Slice work

L

```text
Portfolio load no longer reaches the Feature graph.
```

##### Rework

None.

### S5

```text
The maintainer reads the KPI 13 after-run for the unit side and Portfolio load on a fresh copy of the baseline, and the catalogue entries for these navigations marked closed.
```

#### Promises

P5

#### Depends on

S4

#### Slice work

S

```text
The unit-side payoff and the closed catalogue are on record.
```

##### Rework

None.
