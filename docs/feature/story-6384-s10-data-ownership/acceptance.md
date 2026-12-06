# Acceptance brief: story\-6384\-s10\-data\-ownership

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Every table of the EF model (the 45 DbSet tables, the 8 entity tables without a DbSet and the 2 join tables) has exactly one named owner context in the code catalogue. The ownership completeness test passes today and, when a mapped table has no owner or an owner entry has no mapped table, fails naming the entity (observable through architecture-rules on the ownership class).
```

```text
A passing completeness test does not show the chosen owner of each table is the right one, nor that the 45+8+2 counts are real; the user cannot see the failure message unless a counter-case is run.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
The cross-context table-write rule passes today and fails naming the writer when code of one context writes a table owned by another. The three inline lists (cross-context writers, Platform-by-design writers, writers not yet in a module) are each compared both ways, so a stale entry or a new writer fails the build, and only shrink (observable through architecture-rules on the write-ownership class).
```

```text
The oracle sees the lists match today's code; it does not see that a list was not padded to hide a writer, nor that the failing message names the writer.
```

None.

None.

None.

#### E3

##### Promises

P3

```text
The navigation rule passes today and fails naming the offender as Type.Navigation when an entity navigates into an entity of another context. Today's offenders sit in an inline baseline compared both ways that only shrinks, and a navigation hidden from the model is still counted (observable through architecture-rules on the navigation-ownership class).
```

```text
The oracle sees today's baseline equals today's navigations; it does not see that the baseline is complete against the real model, or that a hidden navigation really stays in the rule.
```

None.

None.

None.

#### E4

##### Promises

P4

```text
FeaturePortfolio and DeliveryFeature join tables carry the same table name, column names, keys and delete behaviour as before, now pinned explicitly, and ForecastFingerprint has no navigation to Portfolio and holds only its id (observable through ef-model-unchanged and backend-tests on the join-table pin class).
```

```text
A pin test shows the explicit configuration equals the model, not that it equals what production databases already hold; a renamed column would only show in a migration check on both providers.
```

None.

None.

None.

#### E5

##### Promises

P5

```text
Team exposes no WorkItems navigation, and a team update logs the same item count as before for the same data (observable through architecture-rules on the navigation baseline and backend-tests on the team update class).
```

```text
The logged count is checked for the cases the test builds; the oracle does not see counts for teams with archived, closed or cross-team items unless those are included.
```

None.

None.

None.

#### E6

##### Promises

P6

```text
The EF model is unchanged on both providers (no schema or migration difference, same foreign keys and cascades, a Report still goes when its unit goes), and no API route, DTO shape, response, event, snapshot value, single-store or backup/restore behaviour changes (observable through ef-model-unchanged and backend-tests on the existing API, snapshot and backup classes).
```

```text
The model-unchanged probe sees the EF model, not HTTP responses or backup files; unchanged API, events and snapshots rest on the existing test classes, which may not cover every route.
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
