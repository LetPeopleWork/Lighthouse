# Acceptance brief: story\-6540\-connection\-read\-only

## Slices

### S1

##### Covers

P2

```text
A System Admin creates a Jira connection
```

```text
The connection handed to storage holds exactly one predefined Flagged row with the tracker-resolved reference
```

```text
A new Jira connection shows its Flagged field from the first read
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

CreatingAJiraConnection\_StoresItWithOneFlaggedRowCarryingTheResolvedReference

```text
a create that adds the row after storing it, or a duplicate row, is only partly seen
```

###### Obligations



##### Covers

P2

```text
A System Admin creates a connection of a tracker without predefined fields
```

```text
No predefined row is stored
```

```text
Other trackers get no invented field
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

CreatingAConnectionOfATrackerWithoutPredefinedFields\_StoresItWithoutAnyPredefinedRow

```text
a create that adds a row for every tracker would be rejected
```

###### Obligations


##### Covers

P1

P2

```text
A System Admin reads a Jira connection whose stored Flagged field has an out-of-date reference while the tracker resolves another
```

```text
Flagged is shown once as predefined with its stored id and the tracker-resolved reference; no save or update was requested and the stored row, row count and concurrency token are unchanged
```

```text
The admin sees the same Flagged field as before and reading it changes nothing in storage
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

ReadingAConnectionWhoseFlaggedFieldIsStale\_ShowsItOnceWithItsStoredIdAndTheResolvedReference\_AndStoresNothing

```text
a read that serves the resolved reference but persists it, or serves the stale reference, or serves two Flagged rows or id 0
```

###### Obligations



##### Covers

P1

```text
A System Admin reads a Jira connection that has no stored Flagged row
```

```text
No row is added, nothing is saved, no field without a stored id is shown, token unchanged
```

```text
Reading a legacy connection does not create data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

ReadingAConnectionWithoutAFlaggedRow\_StoresNothingAndInventsNoFieldWithoutAnId

```text
a read that serves an invented id-0 Flagged field is rejected by the id check
```

###### Obligations


##### Covers

P2

```text
A System Admin reads a Jira connection whose stored Flagged field already matches the tracker
```

```text
Flagged is shown with the stored id and reference; nothing is stored
```

```text
An up-to-date connection reads exactly as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

ReadingAConnectionWhoseFlaggedFieldIsUpToDate\_ShowsItUnchangedAndStoresNothing

```text
a read that serves the right field but saves needlessly is rejected only by the no-store-call check
```

###### Obligations


##### Covers

P2

```text
A System Admin reads a connection of a tracker with no predefined fields
```

```text
Stored fields are shown as stored; nothing is stored
```

```text
Other trackers show unchanged fields
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/ConnectionReadIsReadOnlyTest\.cs

ReadingAConnectionWhoseTrackerHasNoPredefinedFields\_ShowsItsStoredFieldsAsTheyAreAndStoresNothing

```text
a read that adds a predefined row for a tracker that has none is rejected by the row comparison
```

###### Obligations


##### Covers

P1

```text
Every read action of the API controllers is inspected in the compiled code, helpers and async parts included
```

```text
None reaches Add, Update, Remove, ApplyConcurrencyTokenForEdit or SaveChanges of the connection store
```

```text
No future read can silently change stored connection data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionReadsWriteNothingArchitectureTest\.cs

NoReadActionOfTheApiReachesAWriteOfTheConnectionStore

```text
a write done outside the controller types, for example by a service a read calls, is not seen
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
Reading one connection with GET leaves the stored connection exactly as it was: the same fields and no new or changed record afterwards.
```

```text
Checks only the connection as the user reads it; does not see writes to other tables, logs or audit records caused by the read.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
After the connection is created, saved or refreshed, the System Admin sees the predefined Flagged field exactly once, not duplicated or missing.
```

```text
Covers the three named triggers only; does not cover a reload after an unrelated change or a connection whose field was edited outside Lighthouse.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
The predefined Flagged field shows the same stable id on every read and the Reference the connector resolves, including when the stored Reference had drifted.
```

```text
Cannot see the connector's resolution logic; observes only the displayed id and Reference, not whether the Jira field lookup itself is correct.
```

None.

None.

None.

#### E4

##### Promises

P1

```text
A GET of one connection shows its predefined Flagged field and changes nothing stored for that connection.
```

```text
Sees only the connection as the read returns it and the architecture rule verdict; does not see writes to other tables, logs or audit records caused by the read, nor a write path outside the rule's scope.
```

None.

None.

```text
backend-tests ConnectionReadIsReadOnlyTest; architecture-rules ConnectionReadsWriteNothing
```

#### E5

##### Promises

P2

```text
After a Jira connection is created, saved or started, a read shows its predefined Flagged field exactly once, with a stable id and the Reference the connector resolves.
```

```text
Sees the field only as the served connection shows it; does not see the stored record's field count directly, a reload after an unrelated change, or a field edited outside Lighthouse.
```

None.

None.

```text
backend-tests PredefinedAdditionalFields; backend-tests Slice05PredefinedField
```

### Waivers

None.

## Charter

None.

## Examination

### E1

not_examined

```text
No public GET or Jira connection surface reachable: public workspace empty (O1); admitted probes do not exercise connection read or predefined Flagged field (O2). Prerequisite: a public HTTP or UI capture of GET one Jira connection against a fixture with stale Flagged Reference, owner: evidence-capture owner (acceptance/producer harness exposure of a public probe).
```

### E2

not_examined

```text
No public GET or Jira connection surface reachable: public workspace empty (O1); admitted probes do not exercise connection read or predefined Flagged field (O2). Prerequisite: a public HTTP or UI capture of GET one Jira connection against a fixture with stale Flagged Reference, owner: evidence-capture owner (acceptance/producer harness exposure of a public probe).
```

### E3

not_examined

```text
No public GET or Jira connection surface reachable: public workspace empty (O1); admitted probes do not exercise connection read or predefined Flagged field (O2). Prerequisite: a public HTTP or UI capture of GET one Jira connection against a fixture with stale Flagged Reference, owner: evidence-capture owner (acceptance/producer harness exposure of a public probe).
```
