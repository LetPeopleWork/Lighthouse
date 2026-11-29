# Acceptance brief: story\-6735\-s05h\-a\-small\-table\-ports

## Slices

None.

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
