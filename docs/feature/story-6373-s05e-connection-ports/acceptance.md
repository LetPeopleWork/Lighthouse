# Acceptance brief: story\-6373\-s05e\-connection\-ports

## Slices

### S1

##### Covers

P1

```text
Scan the compiled product for types in Organisation set-up and the single-connection controller that still depend on the connection repository, and inspect the public members of the two connection ports
```

```text
No dependent is listed; both ports exist and no public member mentions a query, expression or delegate; the rule itself names a constructor, field and method-body dependent and leaves another table alone
```

```text
A maintainer or CI sees that set-up and the connection controller can no longer reach the whole connection table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest

```text
A type that takes the repository through a property only is still named by the scan; a port that is registered but never injected is not detected here
```

###### Obligations


##### Covers

P1

P3

```text
Read connections by id and ask whether they exist through the reader, over fixed and seeded sets with 0 to 15 connections
```

```text
Each connection comes back with its options, additional fields and write-back mappings and tracked; an absent id finds nothing
```

```text
Callers get the same connection data as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

ConnectionReaderTest

```text
A different row order is not asserted
```

###### Obligations

None.

##### Covers

P1

P3

```text
Update, remove and save connections through the store, over fixed and seeded sets
```

```text
A changed option is stored on save; removing an absent id changes nothing; rows left equal those predicted from the seed
```

```text
Edits and removals leave the same stored rows as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStoreTest\.cs

ConnectionStoreTest

```text
A store saving through the synchronous path is caught by the save scenario, not here
```

###### Obligations

None.

##### Covers

P3

```text
An admin edits a connection name and secret and saves through the connection save, with no token, a stale token and the current token
```

```text
The secret is stored encrypted and decrypts to the plaintext; a stale token is refused and the row is unchanged; the current token succeeds and the token moves
```

```text
A saved secret is still encrypted and two admins cannot overwrite each other
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs

ConnectionSaveAtThePortTest

```text
Already satisfied today; fails only if the ports break encryption or the token check
```

###### Obligations

None.

### S2

##### Covers

P1

```text
Scan the compiled product for what connection health, OAuth, the forecast updater and the two demo backfill handlers depend on
```

```text
None of the five depends on the connection repository, as constructor parameter, field or generic argument in a method body
```

```text
Connections are read by these services only through the closed reader, with no query to build on
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

A\_service\_that\_only\_reads\_connections\_does\_not\_reach\_them\_through\_a\_repository

```text
A type that resolves the repository only inside a method body, or only one of the five migrated
```

###### Obligations



##### Covers

P3

```text
List all connections from the reader over seeded stored sets and an example, then add one more connection
```

```text
Every stored connection, in stored order, with options, additional fields and write-back mappings, tracked; the later connection is absent from the earlier list
```

```text
Callers see the same connections, order and details as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

All\_connections\_come\_in\_stored\_order\_with\_their\_includes\_tracked\_and\_a\_connection\_added\_afterwards\_is\_not\_in\_the\_list

```text
A lazy or untracked list, or one that drops an include or reorders
```

###### Obligations


##### Covers

P3

```text
List all connections over seeded sets of 0 to 15 connections with 0 to 6 options
```

```text
The list equals what was stored, in order, tracked, for every seeded set
```

```text
Callers see the same connections for any amount of data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

Listing\_connections\_answers\_every\_stored\_connection\_in\_stored\_order\_over\_seeded\_sets

```text
A list correct only for small or empty sets
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Connection data reaches production code only through the connection reader and store ports, whose public members expose no query-building types (IQueryable, Expression, Func, Action).
```

```text
Public runtime observations cannot show type-level access paths; this absence is architectural and needs candidate review, not user probing.
```

yes

no

None.

#### E2

##### Promises

P2

```text
An architecture guard exists and fails when any production type outside the composition root and connection persistence adapters depends on the connection repository.
```

```text
The guard's failure behaviour and its coverage of future types are not visible to a product user; a passing run shows only the current tree.
```

yes

yes

None.

#### E3

##### Promises

P3

```text
Connection reads, saves, health checks, demo data and write-backs return the same rows, order, loaded options, additional fields, write-back mappings, concurrency-token outcomes and encrypted-on-save secrets as before the change.
```

```text
Only the captured public surfaces are observable; callers and concurrency or save-scope edge cases that no observation exercises remain unseen.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

None.
