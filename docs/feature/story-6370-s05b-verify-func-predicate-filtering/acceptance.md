# Acceptance brief: story\-6370\-s05b\-verify\-func\-predicate\-filtering

## Slices

### S1

##### Covers

P1

```text
Look up one snapshot by owner on SQLite and Postgres
```

```text
One statement carries a WHERE and only the matching snapshot is tracked
```

```text
A lookup reads one row, not the whole table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_snapshot\_looked\_up\_by\_a\_condition\_is\_the\_only\_snapshot\_read\_and\_tracked

```text
A lookup that filters in memory after reading every row, returning the right row
```

###### Obligations





##### Covers

P1

```text
Look up one Feature by its reference on both providers
```

```text
Statement filters by reference; one Feature with only its Portfolios and forecasts tracked
```

```text
Looking up a Feature reads that Feature's graph only
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_Feature\_looked\_up\_by\_a\_condition\_reads\_and\_tracks\_only\_its\_own\_graph

```text
Filtering the Feature root but still loading and tracking every Feature graph
```

###### Obligations




##### Covers

P1

```text
Ask whether a blocked transition exists for a work item on both providers
```

```text
Answer true; WHERE sent; only the matching row tracked
```

```text
The existence question reads one row
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Asking\_whether\_a\_blocked\_transition\_exists\_reads\_and\_tracks\_only\_the\_match

```text
Exists answering true after reading and tracking the whole table
```

###### Obligations




##### Covers

P2

```text
Ask for a work item that was never blocked
```

```text
Answer false
```

```text
Same answer as before: none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_blocked\_transition\_is\_reported\_missing\_when\_no\_row\_matches

```text
Answering true for any non-empty table
```

###### Obligations


##### Covers

P2

```text
Look up a snapshot owner nobody has
```

```text
No row (null)
```

```text
Same answer as before: none
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_snapshot\_looked\_up\_by\_a\_condition\_nobody\_meets\_gives\_nothing

```text
Returning the first row when nothing matches
```

###### Obligations


##### Covers

P2

```text
Look up an owner that has a Team and a Portfolio snapshot
```

```text
InvalidOperationException
```

```text
Same error as before when two rows match
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_condition\_that\_two\_snapshots\_meet\_is\_refused

```text
Taking the first of two matches
```

###### Obligations


##### Covers

P2

```text
Ask about a work item with two blocked transitions
```

```text
InvalidOperationException
```

```text
Same error as before when two rows match
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Asking\_about\_a\_condition\_that\_two\_blocked\_transitions\_meet\_is\_refused

```text
Answering true without refusing
```

###### Obligations


##### Covers

P1

```text
Read snapshots as a filtered query
```

```text
WHERE sent, one row tracked (control)
```

```text
Filtered queries still reach the database filtered
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

Snapshots\_read\_as\_a\_query\_still\_send\_their\_condition\_to\_the\_database

```text
A recording that never shows a WHERE, making the other checks vacuous
```

###### Obligations


##### Covers

P3

```text
Scan the repository contract and its implementers
```

```text
No public member takes a Func
```

```text
A delegate condition cannot return unnoticed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

NoPublicMemberOfARepositoryTakesADelegateCondition

```text
Only checking the two known members by name
```

###### Obligations


##### Covers

P3

```text
Run the rule over a made-up member taking a Func
```

```text
Member is reported
```

```text
The guard can fail
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

ARepositoryMemberTakingAFuncIsFound

```text
A rule that scans nothing
```

###### Obligations

None.

##### Covers

P3

```text
Run the rule over a made-up member taking an Expression
```

```text
Nothing reported
```

```text
Expression conditions are allowed
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/RepositoryConditionsAreExpressionsArchUnitTest\.cs

ARepositoryMemberTakingAnExpressionIsNotFlagged

```text
A rule that flags every condition parameter
```

###### Obligations

None.

##### Covers

P1

```text
Look up a snapshot with a condition that calls a method the database cannot run (declared failure B1)
```

```text
InvalidOperationException on both providers, no silent whole-table read
```

```text
An untranslatable condition is refused instead of silently reading everything
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_condition\_the\_database\_cannot\_translate\_is\_refused\_instead\_of\_read\_from\_the\_whole\_table

```text
Evaluating the condition in memory over the whole table and returning the matching row
```

###### Obligations


##### Covers

P2

```text
Edit the open flag of a tracked blocked transition without saving, then look the open transition up again
```

```text
The same row is returned, answered from the stored value, on both providers
```

```text
A lookup answers from what is stored, not from an unsaved edit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/RepositoryConditionLookupOnBothProvidersTests\.cs

A\_lookup\_answers\_from\_the\_stored\_value\_after\_an\_unsaved\_edit\_of\_the\_condition\_column

```text
Evaluating the condition in memory over tracked rows, which finds no open transition after the edit
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Looking up one row by a condition on SQLite and on Postgres brings only the matching row back into the application.
```

```text
Returned rows cannot show whether non-matching rows were read and tracked internally; the oracle sees results, not the query or tracked set.
```

yes

no

None.

#### E2

##### Promises

P1

```text
A Feature lookup loads only the matching Feature's graph, not the graphs of other Features.
```

```text
Returned Feature data cannot show whether other Features' graph rows were loaded or tracked when the lookup ran.
```

yes

no

None.

#### E3

##### Promises

P2

```text
A lookup by condition returns the same single row, or none, as it did before the change.
```

```text
Checks the returned value only; does not show the query shape or whether the no-match case is pinned on both providers.
```

yes

no

None.

#### E4

##### Promises

P2

```text
An exists check by condition returns the same yes or no answer as before the change.
```

```text
Checks the boolean answer only; cannot show the database work used to reach it.
```

yes

no

None.

#### E5

##### Promises

P2

```text
When two rows match a lookup by condition, the caller gets the same error as before the change.
```

```text
Does not show whether the exact error type and message are preserved, only that an error occurs.
```

yes

no

None.

#### E6

##### Promises

P3

```text
Adding a shared repository member that takes a Func condition makes an architecture test fail.
```

```text
The architecture test covers only the members it names; it cannot prove no unnamed member takes a Func condition, and no user can observe it.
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
