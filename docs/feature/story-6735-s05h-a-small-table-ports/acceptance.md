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


### S2

##### Covers

P1

```text
Scan every production type for a dependence on the generic app-setting repository
```

```text
No type outside the composition root and the persistence adapters depends on it, with an empty list of exceptions
```

```text
App settings reach the code only through a named store, so no caller can read the whole table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/AppSettingPortsArchUnitTest\.cs

No\_caller\_outside\_the\_composition\_root\_and\_the\_persistence\_adapters\_asks\_for\_the\_app\_setting\_repository

```text
Only constructors are checked and a caller resolving the repository inside a method body slips through
```

###### Obligations


##### Covers

P1

```text
Ask the rule about app settings over made-up callers that hold another table's repository
```

```text
None of those callers is named
```

```text
A type holding another table's repository is never blamed for app settings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/AppSettingPortsArchUnitTest\.cs

The\_rule\_asked\_about\_app\_settings\_leaves\_callers\_of\_other\_tables\_alone

```text
The rule names any type holding any repository
```

###### Obligations


##### Covers

P3

```text
Look up each held key through the store on SQLite and Postgres
```

```text
Each lookup returns the same row as filtering all rows by that key
```

```text
The setting a user reads is the same as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

A\_lookup\_by\_key\_gives\_the\_single\_row\_that\_filtering\_all\_rows\_by\_that\_key\_gives

```text
The lookup returns the first row of the table
```

###### Obligations

None.

##### Covers

P3

```text
Look up a key no setting holds on SQLite and Postgres
```

```text
The lookup answers with nothing
```

```text
A missing setting is still reported as missing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

A\_lookup\_for\_a\_key\_nobody\_holds\_gives\_nothing

```text
An empty placeholder row is returned for an absent key
```

###### Obligations

None.

##### Covers

P3

```text
Look up one key on SQLite and Postgres and record the statements sent
```

```text
A statement carries a WHERE comparing the Key column with the key
```

```text
Reading one setting never loads the whole table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

A\_lookup\_by\_key\_sends\_its\_key\_condition\_to\_the\_database

```text
The whole table is read and filtered in memory
```

###### Obligations

None.

##### Covers

P3

```text
Change one setting, add another, save, then read in a second scope on SQLite and Postgres
```

```text
The changed value and the added row are read back and the untouched row is unchanged
```

```text
Settings a user saves are still there on the next read
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

A\_saved\_added\_and\_changed\_setting\_is\_read\_back\_by\_the\_next\_reader\_and\_leaves\_other\_rows\_alone

```text
Save writes only the added row or rewrites untouched rows
```

###### Obligations

None.

##### Covers

P3

```text
Change one setting and add another with a pending change of another table, then save once, on SQLite and Postgres
```

```text
The pending change of the other table is saved by the same save
```

```text
A change spanning settings and another table is saved together as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/AppSettingStoreParityOnBothProvidersTests\.cs

One\_save\_also\_saves\_the\_pending\_change\_of\_another\_table\_in\_the\_same\_unit\_of\_work

```text
Save writes only the settings table
```

###### Obligations

None.

### S3

##### Covers

P1

```text
A maintainer adds a caller that asks for the generic repository of blackout periods or of recurring blackout rules, and the blackout architecture rule is run
```

```text
No production type outside the composition root and the persistence adapters depends on either generic repository; the rule names every type that does
```

```text
Blackout settings stay reachable only through named stores, so a new caller cannot read or change every member of those tables
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/BlackoutPortsArchUnitTest\.cs

No\_caller\_outside\_the\_composition\_root\_and\_the\_persistence\_adapters\_asks\_for\_a\_blackout\_repository

```text
The rule checks only the period repository, or ignores a repository named in a method body, or reports a caller of another table
```

###### Obligations


##### Covers

P3

```text
Each blackout store is asked, on SQLite and Postgres, to read all rows, find a row by id, check an id, remove a present and an absent id, and add then save a row
```

```text
Reads return the rows the table holds; an absent id finds nothing and does not exist; id conditions reach the database; removing an absent id leaves the table unchanged and removing a present id removes only that row; an added row is read back with its generated id in a second scope
```

```text
Blackout periods and recurring rules show, change and delete exactly as before on both databases
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/BlackoutStoresParityOnBothProvidersTests\.cs

Removing\_an\_id\_nobody\_holds\_leaves\_the\_table\_unchanged

```text
A remove of an absent id deletes a neighbour row, a lookup reads the whole table and filters in memory, or an added row comes back without its generated id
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
