# Acceptance brief: story\-6735\-s05h\-b\-small\-table\-ports

## Slices

### S1

##### Covers

P1

```text
The refresh-log architecture rule runs over the compiled production code
```

```text
No production type outside the composition root and the persistence adapters asks for the generic repository of the refresh log
```

```text
A new caller that reads or writes the refresh log through the whole-table repository is refused at build time, so every caller uses the narrow named store
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/RefreshLogPortsArchUnitTest\.cs

No\_caller\_outside\_the\_composition\_root\_and\_the\_persistence\_adapters\_asks\_for\_the\_refresh\_log\_repository

```text
A rule that skips the constructor parameter, or lets one allowed exception through, would still accept the refresh log service keeping the generic repository; the empty allow-list over the whole production assembly closes that
```

###### Obligations



##### Covers

P1

```text
The same rule is asked about the refresh log over made-up callers that hold the repository of another table
```

```text
The rule names none of them
```

```text
Callers of other tables are never wrongly refused when the refresh log rule runs
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/RefreshLogPortsArchUnitTest\.cs

The\_rule\_asked\_about\_the\_refresh\_log\_leaves\_callers\_of\_other\_tables\_alone

```text
A rule that names every repository mention regardless of its table would accept the real refresh-log caller list yet wrongly refuse bystanders; the bystander closes that
```

###### Obligations


##### Covers

P1

```text
The rule is asked about a made-up table over made-up callers that take it by constructor parameter, by field and inside a method body
```

```text
The rule names each of the three callers
```

```text
A caller cannot slip past the refresh-log rule by the way it asks for the repository
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/RefreshLogPortsArchUnitTest\.cs

The\_rule\_names\_a\_caller\_that\_takes\_holds\_or\_resolves\_the\_repository\_of\_a\_table\_it\_is\_asked\_about

```text
A rule that scans only constructors would pass the production check yet miss a field or a method-body resolution; the three made-up callers close that
```

###### Obligations


##### Covers

P1

```text
The list of files outside the repositories folder that call the predicate read is compared with the code
```

```text
The refresh log service is no longer on the list, the list holds twelve files, and a listed file that no longer calls is named
```

```text
The count of callers of the whole-table predicate read shrinks by one and cannot grow
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryLeakRatchetArchUnitTest\.cs

GetAllByPredicate\_IsCalledOnlyFromTheFilesOnTheList

```text
A service that still reads its history through the predicate read would stay unnoticed; with its entry removed and the count at twelve it is named until the move
```

###### Obligations

None.

##### Covers

P2

```text
Rows of two entities and two types with equal times are stored; the history and the unordered read of one entity are requested on both databases
```

```text
The history lists only that entity's rows newest first with the later-written of equal times first; the unordered read gives the same rows as a set
```

```text
Refresh history shows the same rows in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

The\_history\_of\_one\_entity\_lists\_its\_rows\_newest\_first\_and\_the\_unordered\_read\_gives\_the\_same\_rows

```text
A history ordered by time only, by id only or by the wrong direction, or one without the type or entity filter, would still pass a single-entity example; the noise rows and the tie close those
```

###### Obligations


##### Covers

P2

```text
The history and the unordered read are requested for a type and entity nobody holds, while other rows exist
```

```text
Both reads give an empty list
```

```text
A refresh of a new entity prunes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

A\_type\_and\_entity\_nobody\_holds\_has\_an\_empty\_history\_and\_an\_empty\_unordered\_read

```text
A read that falls back to another entity's rows or to null would still pass the filled-table examples; the empty answer next to stored rows closes that
```

###### Obligations


##### Covers

P2

```text
The history and then the unordered read of one entity are requested and the statements sent to each database are recorded
```

```text
One statement per read; each carries a WHERE on entity id and type and the history also ORDER BY time descending then id descending
```

```text
Reading one entity's refresh history does not read the whole table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Each\_read\_of\_one\_entity\_sends\_its\_type\_and\_entity\_condition\_and\_the\_history\_its\_order\_to\_the\_database

```text
A read that loads the whole table and filters in memory returns the same rows and would pass every row test; only the recorded statement shows the missing condition
```

###### Obligations


##### Covers

P2

```text
Rows of several entities and types are stored and everything is read
```

```text
Every stored row comes back, as a set
```

```text
The refresh log listing and the orphan removal see every row as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Reading\_everything\_gives\_the\_rows\_of\_every\_entity\_and\_type

```text
A whole-table read limited to one type or entity would pass the single-entity cases; six rows over two types and entities close that
```

###### Obligations


##### Covers

P2

```text
A change to another table is pending in the same scope and the store saves
```

```text
The other table's change is written too
```

```text
A caller that changes two tables still has both written by one save
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

One\_save\_also\_saves\_the\_pending\_change\_of\_another\_table\_in\_the\_same\_unit\_of\_work

```text
A save that writes only refresh-log rows would pass every refresh-log row test and leave the other change unsaved; the pending feature row shows it
```

###### Obligations


##### Covers

P2

```text
An entry with every field and findings is added and saved, then read in a second scope
```

```text
The second reader sees the entry equal in every field including its findings
```

```text
A logged refresh is shown with everything it recorded
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

An\_added\_entry\_with\_findings\_is\_read\_back\_equal\_by\_the\_next\_reader\_once\_saved

```text
A store that saved the entry without its findings or with a field left at default would pass a name-only check; the full-field comparison closes that
```

###### Obligations


##### Covers

P2

```text
One entry is taken from the store, removed and saved while others are stored
```

```text
A new reader sees every row except the removed one
```

```text
Removing one refresh-log entry leaves its neighbours
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

A\_removed\_entry\_is\_gone\_for\_the\_next\_reader\_once\_saved\_and\_its\_neighbours\_remain

```text
A remove that deleted the whole entity, or nothing, would pass a check on the removed row alone; the five remaining rows close that
```

###### Obligations


##### Covers

P2

```text
A refresh is logged through the refresh log service on both databases with a retention of two while two stored rows share one time
```

```text
The new entry and the later-written of the two equal rows remain
```

```text
Pruning keeps the newest refreshes by the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Logging\_a\_refresh\_keeps\_the\_later\_written\_of\_two\_rows\_with\_equal\_times\_as\_the\_newer

```text
A history without the id tie-break could keep the older of two equal rows and would pass every case without a tie; the tie case closes that
```

###### Obligations


##### Covers

P2

```text
A refresh is logged with a retention of two while an old row with findings lies beyond the window
```

```text
The two newest rows and the old row with findings remain; the other old rows are removed
```

```text
Refresh history keeps showing the last refresh that judged the settings
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Logging\_a\_refresh\_keeps\_the\_newest\_row\_with\_findings\_even\_beyond\_the\_retention

```text
A service that prunes strictly by the retention would pass the tie and isolation cases and drop the findings row; this case closes that
```

###### Obligations


##### Covers

P2

```text
A refresh is logged for one entity with a retention of one while other entities and another type hold more rows than that
```

```text
Only that entity and type is pruned to the new entry; every other row remains
```

```text
A refresh of one team never removes another team's or a portfolio's history
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RefreshLogStoreParityOnBothProvidersTests\.cs

Logging\_a\_refresh\_prunes\_only\_that\_entity\_and\_type

```text
A prune over the whole table or over the type alone would pass the single-entity cases; rows of another entity and of another type close that
```

###### Obligations


##### Covers

P3

```text
The refresh log service is exercised through its existing unit tests after its dependency changes
```

```text
The existing refresh-log service cases stay green
```

```text
No user sees any change in logging, listing or removing refresh logs
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/WorkItems\/Application\/RefreshLogServiceTest\.cs

RefreshLogServiceTest

```text
A service that changed its answers would still pass the store cases on its own; the unchanged unit cases carry the preserved behaviour
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
The project architecture check passes on the current tree and reports a failure when a new production class depends on the table repository for these tables outside the composition root and persistence adapters.
```

```text
A public run shows only the rule verdict on the tree it is given. It cannot show which port members each caller uses, and it cannot prove that no unobserved violating dependency exists.
```

yes

no

None.

#### E2

##### Promises

P1

```text
The refresh-log, user-profile and API-key-permission flows each work through a role-specific port with only the members that flow uses.
```

```text
A user sees behaviour, not port shape. Member scoping is only visible in source, which the examiner does not read, so no public observation can show it.
```

no

no

None.

#### E3

##### Promises

P2

```text
Calling the refresh-log, user-profile and API-key endpoints before and after the change gives identical responses, and the refresh-log lists entries in the same order.
```

```text
Only the sampled requests are observed. Rows written are seen only through responses, not through the stored data itself, and unsampled inputs are not covered.
```

yes

no

None.

#### E4

##### Promises

P2

```text
A lookup that filters by a condition returns the same rows on SQLite and on Postgres, and the condition is applied by the database and not after loading all rows.
```

```text
A user sees the returned rows, not where the filter ran. Same answers also occur when the filter runs in memory, so the database-side claim needs a query capture that the public run does not provide.
```

yes

yes

```text
Query capture on SQLite and Postgres for the filtering lookups.
```

#### E5

##### Promises

P3

```text
The screens, API routes and response shapes a user sees are unchanged, and no new usage-data event appears after using these flows.
```

```text
Only the sampled screens, routes and events are captured. A usage-data event that is emitted on an unsampled path is not seen, and one sample cannot show machine-wide absence.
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
