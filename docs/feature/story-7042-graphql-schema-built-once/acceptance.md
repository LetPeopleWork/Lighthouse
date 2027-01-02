# Acceptance brief: story\-7042\-graphql\-schema\-built\-once

## Slices

### S1

##### Covers

P1

```text
Two cases that add nothing are alive at the same time and each asks for the reports of its unit
```

```text
Both are answered, and no schema is built from the services of either case
```

```text
A developer's test case no longer pays for building the schema
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CasesShareOneGraphQlSchemaTest\.cs

Cases\_alive\_at\_the\_same\_time\_are\_answered\_without\_a\_schema\_built\_from\_their\_own\_services

```text
Each case builds a schema from services other than its own; the measured time per case shows that
```

###### Obligations

None.

##### Covers

P1

```text
Two tests read the schema without adding to it
```

```text
Both are handed the same schema
```

```text
Readers of the schema use the one built schema
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CasesShareOneGraphQlSchemaTest\.cs

Tests\_that\_only\_read\_the\_schema\_are\_handed\_the\_same\_one

```text
Readers share a schema that the asking cases do not use
```

###### Obligations

None.

##### Covers

P2

P3

```text
Three cases alive together ask in turn; one has a stand-in that answers nothing to list
```

```text
Each is answered from its own database, and only the case with the stand-in gets it
```

```text
Data and stand-ins never carry from one case to another
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CasesShareOneGraphQlSchemaTest\.cs

Each\_case\_is\_answered\_from\_its\_own\_database\_and\_its\_own\_stand\_ins

None.

###### Obligations

None.

##### Covers

P4

```text
One case adds a field and asks it, then a case that added nothing asks the same
```

```text
The first is answered; the second is told the field does not exist
```

```text
A case gets its addition and no other case sees it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CasesShareOneGraphQlSchemaTest\.cs

A\_field\_one\_case\_added\_is\_unknown\_to\_the\_other

None.

###### Obligations

None.

##### Covers

P2

```text
Two cases are inside their request at the same time and both fail unexpectedly
```

```text
Each log holds its own error and not the other's
```

```text
A developer reads only the errors of the failing case
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/CasesShareOneGraphQlSchemaTest\.cs

An\_unexpected\_error\_is\_in\_the\_log\_of\_the\_case\_it\_happened\_in\_only

None.

###### Obligations

None.

##### Covers

P6

```text
The compiled product is read for the services it hands the schema
```

```text
Only the log is handed over
```

```text
A new service handed to the schema is noticed before a case silently gets a shared one
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/GraphQl\/TheSchemaIsHandedOnlyTheLogTest\.cs

The\_schema\_is\_handed\_no\_service\_but\_the\_log

```text
The product hands a service to the schema by another means than the one that is read
```

###### Obligations

None.

##### Covers

P5

```text
The tests are listed by name before and after the change
```

```text
No test is gone or weakened and no product file changed
```

```text
The same tests protect the product as before
```

##### Disposition

NotTested

```text
No port observes the list of tests or the diff; it is compared at delivery
```

root

## Expectations

### Rows

#### E1

##### Promises

P1

```text
Running the GraphQL test cases that add nothing to the schema builds the schema once for the whole run, not once per case.
```

```text
Shows only test names and outcomes, not how many times the schema was built or how long building took.
```

yes

no

None.

#### E2

##### Promises

P2

```text
Each test case starts with an empty database, its own services and its own log; results do not change with case order or with classes run in parallel.
```

```text
Covers only the orders and parallel runs actually executed; timing-dependent interleavings and leftovers in unexecuted cases are not seen.
```

yes

no

None.

#### E3

##### Promises

P3

```text
A test case that replaces a service with a stand-in gets that stand-in, and no other case gets it.
```

```text
Sees only the cases that were run and the stand-ins they reported; a stand-in leaking into a case not named in the run stays invisible.
```

yes

no

None.

#### E4

##### Promises

P4

```text
A test case that adds to the schema sees its addition, and no other case sees it.
```

```text
Sees only the additions exercised by the run; an addition that leaks into a case outside the selected fragment is not visible.
```

yes

no

None.

#### E5

##### Promises

P5

```text
Before and after the change, the same tests exist under the same names, none is removed or weakened, and no product code changes.
```

```text
Name comparison shows presence, not whether an assertion inside a test body was weakened, and it does not show source diffs.
```

yes

no

None.

#### E6

##### Promises

P6

```text
The schema is given no service of a test case except its log, and a check fails when that changes.
```

```text
Shows only whether the check passes or fails in the runs made; it cannot show that the check covers every service or that no unrun path breaks it.
```

yes

no

None.

### Waivers

None.

## Charter

None.

## Examination

### E1

met

#### Observations

```text
Probe backend-tests fragment CasesShareOneGraphQlSchemaTest, exit 0: 5 of 5 passed: Tests_that_only_read_the_schema_are_handed_the_same_one; Each_case_is_answered_from_its_own_database_and_its_own_stand_ins; Cases_alive_at_the_same_time_are_answered_without_a_schema_built_from_their_own_services; A_field_one_case_added_is_unknown_to_the_other; An_unexpected_error_is_in_the_log_of_the_case_it_happened_in_only. Output: probe output only, no counts of schema builds or timings besides per-test durations (1 ms for the read-only test).
```

### E2

not_examined

#### Observations

```text
Probe backend-tests fragment CasesShareOneGraphQlSchemaTest, exit 0: 5 of 5 passed: Tests_that_only_read_the_schema_are_handed_the_same_one; Each_case_is_answered_from_its_own_database_and_its_own_stand_ins; Cases_alive_at_the_same_time_are_answered_without_a_schema_built_from_their_own_services; A_field_one_case_added_is_unknown_to_the_other; An_unexpected_error_is_in_the_log_of_the_case_it_happened_in_only. Output: probe output only, no counts of schema builds or timings besides per-test durations (1 ms for the read-only test).
```

```text
Partial: per-case database, services and log seen in one fixed-order run (O1). Any-order and parallel-class runs are not covered by the declared commands, so the order and parallel part of the promise is not shown. Evidence-capture owner: the examine-command owner, via a declared run with reordered or parallel classes.
```

#### Waiver

None.

### E3

met

#### Observations

```text
Probe backend-tests fragment CasesShareOneGraphQlSchemaTest, exit 0: 5 of 5 passed: Tests_that_only_read_the_schema_are_handed_the_same_one; Each_case_is_answered_from_its_own_database_and_its_own_stand_ins; Cases_alive_at_the_same_time_are_answered_without_a_schema_built_from_their_own_services; A_field_one_case_added_is_unknown_to_the_other; An_unexpected_error_is_in_the_log_of_the_case_it_happened_in_only. Output: probe output only, no counts of schema builds or timings besides per-test durations (1 ms for the read-only test).
```

### E4

met

#### Observations

```text
Probe backend-tests fragment CasesShareOneGraphQlSchemaTest, exit 0: 5 of 5 passed: Tests_that_only_read_the_schema_are_handed_the_same_one; Each_case_is_answered_from_its_own_database_and_its_own_stand_ins; Cases_alive_at_the_same_time_are_answered_without_a_schema_built_from_their_own_services; A_field_one_case_added_is_unknown_to_the_other; An_unexpected_error_is_in_the_log_of_the_case_it_happened_in_only. Output: probe output only, no counts of schema builds or timings besides per-test durations (1 ms for the read-only test).
```

### E5

not_examined

#### Observations

```text
Probe test-suite-compare base 58b0fb4398 vs HEAD (candidate d18c8f62a): base 21701 tests, candidate 21707; base tests missing from candidate: 0; tests only in candidate: 6 (5 in CasesShareOneGraphQlSchemaTest, 1 in TheSchemaIsHandedOnlyTheLogTest); production files that differ: 0; other files that differ (tests, docs, scripts) not listed: 21. Name comparison shows presence of tests by name only; it shows no assertion content and no weakening.
```

```text
Partial: presence of the same tests by name (none removed) and zero production files changed are observed (O5). Assertion weakening is not visible from names or file lists. Evidence-capture owner: the reviewer of test bodies, via a test-body comparison the examiner cannot run.
```

#### Waiver

None.

### E6

not_examined

#### Observations

```text
Probe backend-tests fragment TheSchemaIsHandedOnlyTheLogTest, exit 0: 1 of 1 passed: The_schema_is_handed_no_service_but_the_log.
```

```text
Partial: the schema being handed no service but the log passes in the run (O2). That a check fails when this changes is not shown: it needs a deliberate break the examiner may not make. Evidence-capture owner: the acceptance designer, via a deliberate-break run of the check.
```

#### Waiver

None.
