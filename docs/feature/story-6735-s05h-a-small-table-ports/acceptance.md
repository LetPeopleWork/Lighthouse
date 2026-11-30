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


### S4

##### Covers

P1

```text
Scan every production type for a dependence on the generic OAuth credential repository, and ask the rule over made-up callers by constructor parameter, field and method body, plus a caller of another table
```

```text
No production type outside the composition root and the persistence adapters depends on it; each made-up kind of caller is named; the bystander is not
```

```text
A new caller that reaches every OAuth credential through the whole-table repository is refused at build time, so callers use the narrow reader or store
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OAuthCredentialAndFeaturePortsArchUnitTest\.cs

OAuthCredentialAndFeaturePortsArchUnitTest

```text
A rule that scans only constructors, or names any repository mention regardless of table, would still accept a method-body resolution or blame a bystander
```

###### Obligations


##### Covers

P2

```text
Scan every production type for taking, holding or resolving the generic Feature repository, and ask the same rule over made-up callers including one that only uses a derived interface
```

```text
None of the three former callers is named; the three kinds of made-up caller are named; a caller of the derived interface is not
```

```text
The write-back service, the rank-change forecast trigger and the over-time fill use the Feature repository interface, which is the same instance
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/OAuthCredentialAndFeaturePortsArchUnitTest\.cs

OAuthCredentialAndFeaturePortsArchUnitTest

```text
Re-adding the generic repository to the over-time fill through the service provider would pass if method-body resolution were not scanned
```

###### Obligations


##### Covers

P3

```text
On SQLite and Postgres, read stored credentials by connection through the named reader, look up one connection and one without a credential
```

```text
All credentials keyed by connection equal the table; the lookup gives the one credential or nothing; the statement carries a WHERE comparing the connection id
```

```text
Connection lists and write-back see the same sign-in state as before and a lookup asks the database for one row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

OAuthCredentialReadsParityOnBothProvidersTests

```text
An AllByConnection that drops a credential or a lookup that filters in memory would pass without the key-set and WHERE checks
```

###### Obligations



##### Covers

P3

```text
On SQLite and Postgres, change a credential and add another through the store, then read in a second scope
```

```text
Stored token strings equal the seed byte for byte after an update; an added credential's tokens are protected once and read back unchanged
```

```text
Sign-ins keep working after a token refresh and no secret is protected twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

Saving\_a\_changed\_credential\_keeps\_its\_stored\_token\_strings\_byte\_for\_byte

```text
A store that re-encodes a token string would pass if tokens were not compared against the seed
```

###### Obligations



##### Covers

P3

```text
On SQLite and Postgres, rename a connection in the scope and save through the credential store
```

```text
The pending change of the connection table is saved by the store save
```

```text
One request still persists every pending change
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

Saving\_through\_the\_credential\_store\_also\_saves\_a\_pending\_change\_of\_another\_table

```text
A store that saves only its own table would pass if no other table change were pending
```

###### Obligations


##### Covers

P3

```text
On SQLite and Postgres, change a credential and add another through the store, then read in a second scope
```

```text
Stored token strings equal the seed byte for byte after an update; an added credential's tokens are protected once and read back unchanged
```

```text
Sign-ins keep working after a token refresh and no secret is protected twice
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/OAuthCredentialReadsParityOnBothProvidersTests\.cs

An\_added\_credential\_is\_read\_back\_by\_the\_reader\_in\_the\_next\_scope\_with\_its\_tokens\_protected\_once

```text
A store that protects the token strings of an added credential twice, or not at all, would pass if the added credential were not read back through the reader in a second scope
```

###### Obligations


### S5

##### Covers

P1

```text
Run the licence architecture rule over the production code, and over made-up callers of another table
```

```text
No production type outside the composition root and the persistence adapters asks for the generic repository of the licence; a caller of another table is never named
```

```text
The licence is kept through a named store, and a new dependency on the generic licence repository is refused
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/LicensePortsArchUnitTest\.cs

LicensePortsArchUnitTest

```text
A rule that names every type holding any repository, or none at all, with the licence service still holding the generic repository
```

###### Obligations




##### Covers

P3

```text
On SQLite and Postgres: read the current licence over one stored row and over none, add then save, remove by id then save, save with another table pending, import a second licence over the stored one then save, read back in a second or third scope
```

```text
Current gives the same row as the first of all rows and nothing for an empty table; an added licence is read back with every field; a removed licence is gone after save; one save writes the other pending change; a licence overwritten with a second import is read back as exactly one row carrying the new fields
```

```text
Licence answers and stored rows are the same as before the move on both providers, including a licence imported over an existing one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LicenseStoreParityOnBothProvidersTests\.cs

LicenseStoreParityOnBothProvidersTests

```text
A store whose Current throws on an empty table, orders the rows, returns an untracked row so that a changed licence is never saved, or whose Save writes only the licence table
```

###### Obligations


##### Covers

P1

```text
Run the Licensing boundary rule after the licence service stops depending on the generic repository
```

```text
The list of Application edges below it no longer names the generic repository, and the compiled code agrees
```

```text
Licensing's module boundary stays exact after the move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/LicensingModuleBoundariesArchUnitTest\.cs

LicensingModuleBoundariesArchUnitTest

```text
A list that keeps the generic repository edge while the code no longer reaches it
```

###### Obligations


##### Covers

P3

```text
On SQLite and Postgres: with one licence stored, import a second verified licence through the licence service, then read the table in a new scope
```

```text
The table holds exactly one licence and it carries every field of the imported licence, the stored licence's fields are gone
```

```text
Importing a new licence over an existing one replaces it, on both providers, as before the move
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/LicenseStoreParityOnBothProvidersTests\.cs

Importing\_a\_second\_licence\_over\_the\_stored\_one\_leaves\_one\_row\_with\_the\_imported\_fields

```text
A service that always adds the imported licence instead of overwriting the stored one: the import fails on the duplicate and the table keeps the old licence or holds two rows
```

###### Obligations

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

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:39Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Per-table architecture rules under Architecture/SmallTablePorts, whose failure was observed when each oracle was written (a caller asking for IRepository<X> turns them red); examiner run: 2,743 architecture rules passed.
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Architecture rules and membership maps that name each reader and store port; PortGivensGuardTest finds every I*Store port by name; full gate 16,293 passed, 0 failed.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
OAuthCredentialAndFeaturePortsArchUnitTest pins the three Feature callers on IFeatureRepository; full gate 16,293 passed, 0 failed.
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Parity tests on SQLite and Postgres show each named read gives the same rows as filtering all rows (92/92 in the examiner run); unchanged API and acceptance suites in the full gate, 16,293 passed, 0 failed.
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Parity tests on SQLite and Postgres read every save, add, remove and overwrite back in a new scope, including the licence import through LicenseService, whose falsifier failed on both providers.
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Parity tests named 'sends its key/id/connection condition to the database' pass on SQLite and Postgres; the readers use Where(key == value) on the context, not a filter over all rows.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe architecture-rules (full run, no fragment) on candidate: Total tests 2743, Passed 2743, Failed 0. Output names rule Only_the_composition_root_and_the_persistence_adapters_may_hold_a_repository with 6 fixture rows (OptionalFeatureRepository True; UsageDataGate, DefaultOptionalFeatureApplier, OptionalFeaturesController False; Program True; OptionalFeatureReader in persistence adapters). Rule The_guard_knows_each_store_port_of_the_small_tables passed for IBlackoutPeriodStore, IRecurringBlackoutRuleStore, IAppSettingStore, IOptionalFeatureStore, IOAuthCredentialStore, ILicenseStore. Output shows test names and fixture args only; no assertion text. No failure rows. Three-Feature-caller and IRepository<LicenseInformation> rows are not named in the output.
```

```text
Probe backend-tests ParityOnBothProviders on candidate: Total tests 92, Passed 92, Failed 0, exit 0. Passed row names cover Sqlite and Postgres for BlackoutPeriods and RecurringBlackoutRules (lookup by id, removing an absent id leaves table unchanged), lookup by key sends its key condition to the database, lookup for a connection sends its connection condition to the database (Sqlite), lookup by key gives the single row that filtering all rows gives, saving a changed credential keeps stored token strings byte for byte (Sqlite, Postgres), a changed current licence and a removed licence are read back by the next reader once saved (Sqlite, Postgres). Output shows test names and pass status only: no SQL text, row values, API response bodies or before-change capture. No OptionalFeature or AppSetting rows named in output.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:39Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Per-table architecture rules under Architecture/SmallTablePorts, whose failure was observed when each oracle was written (a caller asking for IRepository<X> turns them red); examiner run: 2,743 architecture rules passed.
```

### E2

unmet

#### Observations

```text
Probe architecture-rules (full run, no fragment) on candidate: Total tests 2743, Passed 2743, Failed 0. Output names rule Only_the_composition_root_and_the_persistence_adapters_may_hold_a_repository with 6 fixture rows (OptionalFeatureRepository True; UsageDataGate, DefaultOptionalFeatureApplier, OptionalFeaturesController False; Program True; OptionalFeatureReader in persistence adapters). Rule The_guard_knows_each_store_port_of_the_small_tables passed for IBlackoutPeriodStore, IRecurringBlackoutRuleStore, IAppSettingStore, IOptionalFeatureStore, IOAuthCredentialStore, ILicenseStore. Output shows test names and fixture args only; no assertion text. No failure rows. Three-Feature-caller and IRepository<LicenseInformation> rows are not named in the output.
```

```text
Workspace public folder is empty; nwdes examine read returned no document for the root. Declared runners are the only probe surfaces: architecture-rules and backend-tests. No declared runner captures HTTP API responses, live SQL statements, caller constructor declarations or pre-change data. Feature charter is None.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Architecture rules and membership maps that name each reader and store port; PortGivensGuardTest finds every I*Store port by name; full gate 16,293 passed, 0 failed.
```

### E3

unmet

#### Observations

```text
Probe architecture-rules (full run, no fragment) on candidate: Total tests 2743, Passed 2743, Failed 0. Output names rule Only_the_composition_root_and_the_persistence_adapters_may_hold_a_repository with 6 fixture rows (OptionalFeatureRepository True; UsageDataGate, DefaultOptionalFeatureApplier, OptionalFeaturesController False; Program True; OptionalFeatureReader in persistence adapters). Rule The_guard_knows_each_store_port_of_the_small_tables passed for IBlackoutPeriodStore, IRecurringBlackoutRuleStore, IAppSettingStore, IOptionalFeatureStore, IOAuthCredentialStore, ILicenseStore. Output shows test names and fixture args only; no assertion text. No failure rows. Three-Feature-caller and IRepository<LicenseInformation> rows are not named in the output.
```

```text
Workspace public folder is empty; nwdes examine read returned no document for the root. Declared runners are the only probe surfaces: architecture-rules and backend-tests. No declared runner captures HTTP API responses, live SQL statements, caller constructor declarations or pre-change data. Feature charter is None.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
OAuthCredentialAndFeaturePortsArchUnitTest pins the three Feature callers on IFeatureRepository; full gate 16,293 passed, 0 failed.
```

### E4

unmet

#### Observations

```text
Probe backend-tests ParityOnBothProviders on candidate: Total tests 92, Passed 92, Failed 0, exit 0. Passed row names cover Sqlite and Postgres for BlackoutPeriods and RecurringBlackoutRules (lookup by id, removing an absent id leaves table unchanged), lookup by key sends its key condition to the database, lookup for a connection sends its connection condition to the database (Sqlite), lookup by key gives the single row that filtering all rows gives, saving a changed credential keeps stored token strings byte for byte (Sqlite, Postgres), a changed current licence and a removed licence are read back by the next reader once saved (Sqlite, Postgres). Output shows test names and pass status only: no SQL text, row values, API response bodies or before-change capture. No OptionalFeature or AppSetting rows named in output.
```

```text
Workspace public folder is empty; nwdes examine read returned no document for the root. Declared runners are the only probe surfaces: architecture-rules and backend-tests. No declared runner captures HTTP API responses, live SQL statements, caller constructor declarations or pre-change data. Feature charter is None.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Parity tests on SQLite and Postgres show each named read gives the same rows as filtering all rows (92/92 in the examiner run); unchanged API and acceptance suites in the full gate, 16,293 passed, 0 failed.
```

### E5

unmet

#### Observations

```text
Probe backend-tests ParityOnBothProviders on candidate: Total tests 92, Passed 92, Failed 0, exit 0. Passed row names cover Sqlite and Postgres for BlackoutPeriods and RecurringBlackoutRules (lookup by id, removing an absent id leaves table unchanged), lookup by key sends its key condition to the database, lookup for a connection sends its connection condition to the database (Sqlite), lookup by key gives the single row that filtering all rows gives, saving a changed credential keeps stored token strings byte for byte (Sqlite, Postgres), a changed current licence and a removed licence are read back by the next reader once saved (Sqlite, Postgres). Output shows test names and pass status only: no SQL text, row values, API response bodies or before-change capture. No OptionalFeature or AppSetting rows named in output.
```

```text
Workspace public folder is empty; nwdes examine read returned no document for the root. Declared runners are the only probe surfaces: architecture-rules and backend-tests. No declared runner captures HTTP API responses, live SQL statements, caller constructor declarations or pre-change data. Feature charter is None.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Parity tests on SQLite and Postgres read every save, add, remove and overwrite back in a new scope, including the licence import through LicenseService, whose falsifier failed on both providers.
```

### E6

unmet

#### Observations

```text
Probe backend-tests ParityOnBothProviders on candidate: Total tests 92, Passed 92, Failed 0, exit 0. Passed row names cover Sqlite and Postgres for BlackoutPeriods and RecurringBlackoutRules (lookup by id, removing an absent id leaves table unchanged), lookup by key sends its key condition to the database, lookup for a connection sends its connection condition to the database (Sqlite), lookup by key gives the single row that filtering all rows gives, saving a changed credential keeps stored token strings byte for byte (Sqlite, Postgres), a changed current licence and a removed licence are read back by the next reader once saved (Sqlite, Postgres). Output shows test names and pass status only: no SQL text, row values, API response bodies or before-change capture. No OptionalFeature or AppSetting rows named in output.
```

```text
Workspace public folder is empty; nwdes examine read returned no document for the root. Declared runners are the only probe surfaces: architecture-rules and backend-tests. No declared runner captures HTTP API responses, live SQL statements, caller constructor declarations or pre-change data. Feature charter is None.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-11-30T09:30:40Z
```

```text
The examiner's declared commands show only test names and pass counts; none shows caller declarations, the SQL sent, or API answers before and after. The maintainer waived this observation gap on 2026-11-30.
```

```text
Parity tests named 'sends its key/id/connection condition to the database' pass on SQLite and Postgres; the readers use Where(key == value) on the context, not a filter over all rows.
```
