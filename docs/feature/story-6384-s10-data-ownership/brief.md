# Product brief: story\-6384\-s10\-data\-ownership

## Request

```text
S10 feature A (Story 6384, Epic 6511): data ownership per context, logical only. Pin both join tables, write the table-ownership catalogue with a completeness test, add the owner-only write rule (b) and the cross-context navigation rule (c) as ratchets that list today's offenders by name, and remove Team.WorkItems. Behaviour-free: no schema change, no API change.
```

## Work

M

```text
Every table has one named owner context, and a build fails when code writes another context's table or adds a navigation into it, so the contexts can be split later without guessing who owns what.
```

### Rework

None.

## Promises

### P1

Outcome

```text
The Lighthouse maintainer and the CI build can rely on every database table (the 45 DbSets, the 8 entity tables without a DbSet and the 2 join tables) having exactly one named owner context. The catalogue is written in code and a completeness test fails, naming the entity, when a mapped table has no owner or an owner entry has no mapped table.
```

#### Amendment

None.

### P2

Outcome

```text
The CI build fails, naming the writer, when code in one context writes a table owned by another context. Today's cross-context writers, the Platform-by-design writers and the writers not yet in a module are listed by name in inline lists that are compared both ways and only ever shrink.
```

#### Amendment

None.

### P3

Outcome

```text
The CI build fails, naming the offender as Type.Navigation, when an entity gains a navigation into an entity of another context. Today's offenders are listed by name in an inline baseline compared both ways that only ever shrinks, and hiding a navigation does not remove it from the rule.
```

#### Amendment

None.

### P4

Outcome

```text
Both join tables (FeaturePortfolio and DeliveryFeature) are pinned explicitly with today's table, column, key and delete behaviour, so removing a navigation later cannot rename a join column. ForecastFingerprint no longer navigates to Portfolio and refers to it by id only.
```

#### Amendment

None.

### P5

Outcome

```text
Team no longer exposes WorkItems as a navigation, and the item count the team update logs stays the same number it logs today.
```

#### Amendment

None.

### P6

Outcome

```text
Nothing the user sees or any client sees changes: no schema change on either provider, no API route, DTO shape or response change, foreign keys and cascades unchanged (a Report still goes when its unit goes), events and snapshot values unchanged, single store and backup/restore unchanged.
```

#### Amendment

None.

## Scope

```text
Feature A rows S10-1..S10-5: pin both join tables, remove ForecastFingerprint.Portfolio, the TableOwnership catalogue with its completeness test, rule (b) owner-only writes and rule (c) no cross-context navigation as ratchets listing today's offenders by name, and removal of Team.WorkItems (and DefaultSizeGuess.Portfolio if nothing relies on it). Documentation: ARCHITECTURE.md section 8 ownership table, one new ADR, one pointer line in ADR-270. Persona: the Lighthouse maintainer and the CI build; no end-user change.
```

```text
Feature B rows S10-6..S10-9 (W1 manual rank port, W3 and W2 demo backfill and FeatureWork clean-up, the connection-by-id callers, removing the unit-to-connection navigation) are a separate nwdes feature that runs after S13 feature B, and are not part of this feature.
```

```text
Physical separation of any kind (database, schema, table prefix or file per context) and any removal or replacement of foreign keys, cascades or joins in the database. Any schema change, API route or DTO change, new migration, or new domain event.
```

```text
Resolving W4 (Teams.FetchFingerprint) and W5 (Portfolios.ForecastInputFingerprint): they stay on the rule (b) exception list; W4 is resolved by Epic 6455 and W5 by the contract step of Epic 6474. Also out: LeafCapacity.Team removal (insert-time FK fix-up) and the Q8 additional-field and write-back tables moving to Organisation set-up (Epic 6349).
```

## Decisions

```text
Logical ownership only; database FKs and cascades stay; no physical separation (Epic decision D-6264-13).
```

#### Status

Confirmed


```text
Eleven contexts are the owner vocabulary (D-6264-16); owners follow S08's aggregates (Q4, Q5, Q8, Q11) and ADR-270; every table has exactly one owner, the Platform lane holding only UsageDataConsents.
```

#### Status

Confirmed


```text
Two nwdes features because the Story needs more than five slices: this feature A (S10-1..5) and feature B (S10-6..9). Feature B runs after S13 feature B (maintainer, DESIGN hold 2026-12-05).
```

#### Status

Confirmed


```text
Pin both join tables with UsingEntity before any skip navigation goes, because EF names join columns after navigations and a rename is not expand-only; S10-1 lands before S13 feature B removes Portfolio.Features (maintainer, DESIGN hold).
```

#### Status

Confirmed


```text
Rules (b) and (c) are IL and EF-model architecture tests with inline lists compared both ways (ADR-268); repository-level and runtime enforcement are rejected. Rule (c) counts hidden navigations. No formal model: they are static facts about compiled code and EF metadata.
```

#### Status

Confirmed


```text
A new ADR (number from origin/main when written) records the ownership rules, not folded into ADR-291 (maintainer, DESIGN hold). W4 stays on the exception list with no separate follow-up Story.
```

#### Status

Confirmed


```text
Rigor per slice (maintainer, 2026-12-05): thorough for S10-1 and S10-5, standard for S10-2, S10-3, S10-4. AFK chain S13 A, S10 A, S13 B, S10 B. No review window: behaviour-free.
```

#### Status

Confirmed


```text
S13 feature A has shipped since the design measure (b354940a4): the Feature to WhenForecast/StartForecast navigations and the forecast rows' Team navigations are gone, so the rule (c) baseline starts shorter than the design's list of about 20; the two-way check yields the exact list and the delivering slices record the re-measured counts.
```

#### Status

Confirmed


```text
R1 (navigation-only removal leaves both models equal to their snapshots), R2 (UsingEntity pin equals today's schema) and R3 (start-up Migrate accepts the model) are INDETERMINATE until S10-1 runs them. If R1 or R2 fails, the Story stops at (a)+(b) and records why.
```

#### Status

Open

Design

```text
Whether W2 (Team deletion deleting FeatureWork rows) can be resolved depends on a unit-deleted event that may not exist; settled in feature B, not here.
```

#### Status

Open

Design

## Journey

```text
Maintainer sees every table assigned to one named owner context in code and in the architecture document.
```

```text
Not supplied.
```

```text
A contributor in one context writes another context's table or adds a navigation into its entity; the architecture tests fail in CI naming the writer or Type.Navigation.
```

```text
Not supplied.
```

```text
Maintainer removes an offender; the inline list must shrink in the same change, and the build fails both ways if it does not.
```

```text
Not supplied.
```

## Slices

### S1

```text
The maintainer sees FeaturePortfolio and DeliveryFeature pinned explicitly in the EF mapping with today's table, column, key and delete behaviour, and ForecastFingerprint mapped by Portfolio id with no navigation. NoPendingModelChangesTest is green and unmodified on both providers, which answers the spike's open checks R1 and R2; the answers are recorded in feature-delta.md. Nothing else changes.
```

#### Promises

P4

P6

#### Depends on

None.

#### Slice work

M

```text
Removing Portfolio.Features later cannot rename a join column, the one trap that would force a non-expand-only schema change.
```

##### Rework

None.

### S2

```text
The maintainer sees a table-ownership catalogue in code (entity, owning context, aggregate) and a completeness test that names an unowned mapped entity, an owner entry with no mapped entity, or a module entity whose namespace disagrees with its owner. The ownership table appears in ARCHITECTURE.md section 8, a new ADR records the rules, and ADR-270 gains one pointer line.
```

#### Promises

P1

P6

#### Depends on

S1

#### Slice work

S

```text
Every table has one named owner, so contexts can be split later without guessing.
```

##### Rework

None.

### S3

```text
The maintainer sees the owner-only write rule fail naming the writer type and table when a planted fixture writes another context's table, and pass with today's three inline lists (cross-context writers, Platform writes by design, writers not yet in a module) compared both ways. A listed entry that no longer offends is named too. The ceiling (raw SQL text not parsed, methods on another context's entity not seen as writes) is stated in the test.
```

#### Promises

P2

P6

#### Depends on

S2

#### Slice work

S

```text
A new cross-context write fails the build instead of passing unnoticed.
```

##### Rework

None.

### S4

```text
The maintainer sees the cross-context navigation rule fail naming Type.Navigation when a planted fixture declares a navigation into another context's entity, and pass with today's offenders listed inline both ways. The list is re-measured after S13 feature A, so the forecast navigations and forecast-row Team navigations it removed are not in it.
```

#### Promises

P3

P6

#### Depends on

S3

#### Slice work

S

```text
A new navigation across contexts fails the build.
```

##### Rework

None.

### S5

```text
The maintainer sees Team.WorkItems gone from the model (and DefaultSizeGuess.Portfolio too if nothing relies on it for insert-time fix-up), their entries gone from the cross-context navigation baseline, and a characterisation test, written before the edit, proving the team update logs the same item count as before. No schema change on either provider.
```

#### Promises

P5

P3

P6

#### Depends on

S4

#### Slice work

S

```text
The unit-to-item navigation is gone and the navigation baseline has shrunk.
```

##### Rework

None.
