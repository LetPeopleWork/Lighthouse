# Acceptance brief: story\-6870\-a\-own\-tables\-own\-code

## Slices

### S1

##### Covers

P1

P2

```text
Run the write rule over the compiled backend, with the six lines for reports, report notes, the sizing log, usage data consent and the clean-up of orphaned Features no longer on the list of writers outside a module
```

```text
No writer outside a module writes a report, a report note, a sizing log entry or a usage data consent, or deletes orphaned Features and their work, and neither of the other two lists of writers grows
```

```text
Reports, Refinement, Work Items and the Platform lane keep the code that writes their own tables in their own folder, and nothing a user sees or stores changes
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/DataOwnership\/OnlyTheOwnerWritesItsTablesArchUnitTest\.cs

EveryWriteOfAnotherContextsTableByThePlatformLane\_IsOnThePlatformList\_AndEveryListedWriterStillWrites

```text
A moved class changes a query, a save point, a registration lifetime or a start-up step: this rule reads only who writes which table. Behaviour is held by the existing tests of the four classes (OrphanedFeatureCleanupServiceTests, DeletionTests, ReportRepositoryTest, SizingLogRepositoryTest, UsageDataConsentRepositoryTests); lifetimes by ServiceProviderValidationTest, except a change to transient or a change of one of the three report port forwarders.
```

###### Obligations

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Reports, Refinement, Work Items and the Platform lane write only the tables they own, and the architecture rules refuse a write from one of them to a table of another area. Observed with the architecture-rules command for the write-ownership rules.
```

```text
Shows only the write paths the named rules cover. A write made through a path no rule names, or a write seen only at runtime, is not observed.
```

yes

None.

None.

#### E2

##### Promises

P2

```text
The stored data model does not change: the ef-model-unchanged command reports no change to the stored data model.
```

```text
Shows only the shape of the stored data model. It does not show stored data contents, route answers, or the order of start-up steps.
```

yes

None.

None.

#### E3

##### Promises

P2

```text
Routes, answers and the order of start-up steps stay the same as before. Observed with the backend-tests command for the route, answer and start-up tests.
```

```text
Shows only behaviour that a named test exercises. A route, answer or start-up step no test covers is not observed.
```

yes

None.

None.

#### E4

##### Promises

P3

```text
Organisation set-up fills its own tables at the start, in the same order as before. Observed with the backend-tests command for the organisation set-up tests.
```

```text
Shows the order only on the start path a named test exercises. Other start paths, and set-up on a real organisation, are not observed.
```

yes

None.

None.

#### E5

##### Promises

P4

```text
The API writes a setting once, not twice. Observed with the backend-tests command for the setting-save tests.
```

```text
Counts writes only on the paths a named test exercises. A double write on an untested path is not observed, and no user-visible symptom is captured.
```

yes

None.

None.

#### E6

##### Promises

P4

```text
The API does not fill stored objects piece by piece, and fills the closure record of a Delivery in one write. Observed with the backend-tests command for the Delivery closure and stored-object tests.
```

```text
Shows only the paths a named test exercises. A piece-by-piece fill on an untested path, and any user-visible effect, are not observed.
```

yes

None.

None.

#### E7

##### Promises

P5

```text
The build refuses a Models aggregate that writes a table of another context, and allows an aggregate to write its own table. Observed with the architecture-rules command for the aggregate write rules.
```

```text
Shows only the aggregates the named rules match by name or namespace. An aggregate outside that match, or an indirect write through a helper, is not observed.
```

yes

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
