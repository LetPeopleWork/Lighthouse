# Acceptance brief: story\-6735\-s05h\-a\-small\-table\-ports

## Slices

### S1

##### Covers

P1

```text
The optional-feature architecture rule runs over the compiled production code, and three made-up callers that ask for a table repository by constructor parameter, by field and inside a method body are checked by the same rule
```

```text
The rule names no production type outside the composition root and the persistence adapters that asks for the repository of optional features, names each of the three made-up callers, and leaves a made-up caller of another table alone
```

```text
A new caller that reads or writes optional features through the whole-table repository is refused at build time, so every caller uses the narrow named reader or store
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OptionalFeaturePortsArchUnitTest\.cs

OptionalFeaturePortsArchUnitTest

```text
A rule that scans only constructors, or that names any repository mention regardless of its table, would still accept a caller resolving the repository in a method body or wrongly name a caller of another table; the three made-up callers and the bystander close both gaps
```

###### Obligations


##### Covers

P3

```text
Optional-feature rows that all carry the same Id are stored on SQLite and Postgres, then looked up by key and listed through the named reader, and one row is changed and saved through the named store and read again in a new scope
```

```text
A lookup by key gives the single row that filtering all rows by that key gives, nothing for a key nobody holds, each of the same-Id rows by its own key, the statement sent to the database carries a WHERE on Key, and the saved change is read back with the other rows unchanged
```

```text
Optional features show the same answers and keep the same stored rows as before, on both databases, and a lookup asks the database for one row instead of reading the whole table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OptionalFeatureReadsParityOnBothProvidersTests\.cs

OptionalFeatureReadsParityOnBothProvidersTests

```text
A lookup that reads every row and filters in memory would still return the right row; the recorded WHERE-on-Key check rejects it. A save that rewrites every row would still read back the changed row; the unchanged-rows comparison rejects it
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A developer running the architecture rule check for these tables sees it pass on this candidate and fail when a new production dependency on IRepository<X> for optional features, app settings, blackout periods, recurring blackout rules, OAuth credentials or the licence is added outside the composition root and persistence adapters.
```

```text
Does not show whether each port exposes only the members its callers use, nor whether a table outside the six listed is covered by the rule.
```

yes

no

None.

#### E2

##### Promises

P1

```text
A developer reading the dependency declaration of each of the six caller areas finds a port named for that caller role, not a generic repository type.
```

```text
Reading declarations does not show unused members on a port, and no runtime capture covers it.
```

no

no

None.

#### E3

##### Promises

P2

```text
The three callers that take the generic feature repository now take the feature-specific port, so a developer reading their dependency declarations sees IFeatureRepository and no IRepository<Feature>.
```

```text
Shows declarations only, not whether the feature port exposes the members those three callers use; callers beyond the three named are not covered.
```

yes

no

None.

#### E4

##### Promises

P3

```text
For the same stored data and the same request, the features, settings, blackout periods and licence answers a user sees through the API are the same as before the change.
```

```text
Only the requests actually captured are compared; no pre-change response capture exists for the same data, so no before and after comparison is observable here.
```

yes

no

None.

#### E5

##### Promises

P3

```text
Saving or creating a setting or blackout period through the product leaves the same visible state as before the change.
```

```text
A user cannot see stored row shape or extra writes, only the state the product shows after the write.
```

yes

no

None.

#### E6

##### Promises

P3

```text
On SQLite and Postgres, a filtered lookup of these tables returns only the matching rows, and the filter is applied inside the database.
```

```text
A user sees only the filtered result; the SQL sent to the database is not visible from the product, so only a database query capture can show where the filter ran.
```

yes

yes

None.

### Waivers

None.

## Charter

None.

## Examination

None.
