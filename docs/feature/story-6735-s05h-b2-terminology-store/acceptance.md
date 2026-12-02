# Acceptance brief: story\-6735\-s05h\-b2\-terminology\-store

## Slices

### S1

##### Covers

P1

```text
Ask the architecture rule which production types outside the composition root and persistence adapters take the generic repository of terminology rows
```

```text
No type is named, and a control asking about other tables names none
```

```text
A new use of the generic repository for terminology is refused by a rule
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/TerminologyPortsArchUnitTest\.cs

No\_caller\_outside\_the\_composition\_root\_and\_the\_persistence\_adapters\_asks\_for\_the\_terminology\_repository

```text
A caller that reaches the table through the database context directly, which the rule does not see
```

###### Obligations


##### Covers

P1

```text
Ask the same rule about terminology while a bystander type holds another table's repository
```

```text
The bystander is not named
```

```text
The rule names only callers of the terminology table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/SmallTablePorts\/TerminologyPortsArchUnitTest\.cs

The\_rule\_asked\_about\_terminology\_leaves\_callers\_of\_other\_tables\_alone

```text
A rule that names nothing at all, since the control stays empty also when the rule is blind
```

###### Obligations


##### Covers

P2

```text
Look up a terminology word by key and list all words, on SQLite and Postgres, with rows inserted out of Id order
```

```text
The lookup gives the row that filtering all rows gives, and the list comes in Id order
```

```text
Terminology answers the same words in the same order
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

A\_lookup\_by\_key\_gives\_the\_single\_row\_that\_filtering\_all\_rows\_by\_that\_key\_gives

```text
A store that returns an untracked copy of the right row
```

###### Obligations



##### Covers

P2

```text
List all terminology rows inserted out of Id order on SQLite and Postgres
```

```text
Keys come back in Id order
```

```text
Words are listed in the same order as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

All\_rows\_come\_in\_Id\_order\_whatever\_the\_order\_they\_were\_inserted\_in

```text
Ordering by Key that happens to match Id order in the fixture is rejected only because keys here are not alphabetical
```

###### Obligations


##### Covers

P2

```text
Look up one word by key on SQLite and Postgres and capture the SQL sent
```

```text
A statement filters on the Key column in a WHERE clause
```

```text
Lookups stay fast because the database filters
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Integration\/Containers\/TerminologyStoreParityOnBothProvidersTests\.cs

A\_lookup\_by\_key\_sends\_its\_key\_condition\_to\_the\_database

```text
A lookup that also reads the whole table first and then filters, if one of its statements still carries a WHERE on Key
```

###### Obligations



##### Covers

P2

```text
Look up a key no row holds, then change and save the row found by key, then list an empty table
```

```text
Nothing is found, the saved value is read back by the next reader with the other row unchanged, and an empty table gives an empty list
```

```text
Terminology edits are saved and unknown words are ignored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/TerminologyStoreTest\.cs

A\_value\_changed\_on\_the\_row\_found\_by\_key\_is\_read\_back\_by\_the\_next\_reader\_and\_leaves\_the\_other\_row\_alone

```text
A store that saves but answers a fresh row instead of the tracked one is rejected; one that also rewrites unchanged rows is not
```

###### Obligations




##### Covers

P2

P3

```text
Rename a level, then read the terminology rows through a fresh scope
```

```text
The rows hold the new words
```

```text
Terminology and levels stay in step and nothing changes on screen, in the API or in usage data
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/RenameLevelTest\.cs

An\_admin\_renames\_level\_one\_and\_the\_levels\_and\_Terminology\_answer\_the\_new\_words

```text
A second context for the store: this test reads rows from a fresh scope, so it would fail; but it already passes before the move, so it guards rather than drives
```

###### Obligations



## Expectations

### Rows

#### E1

##### Promises

P1

```text
Terminology names shown in the product still come out the same after the internal callers switch to narrower, role-specific data access; a user sees no difference in any terminology label.
```

```text
User view cannot see which data port a caller uses or whether new code reaches the generic repository; only a structural architecture rule can show that.
```

no

no

None.

#### E2

##### Promises

P2

```text
Terminology answers come back in the same order as before, sorted by Id, for every terminology lookup a user triggers.
```

```text
Only the orderings the capture exercises are seen; ordering under ties or with many rows is not visible from a single screen.
```

yes

no

None.

#### E3

##### Promises

P2

```text
After a level is written, its terminology rows match that level change exactly as before: the same rows are written and none are missing or extra.
```

```text
User view sees the resulting labels but not the rows written underneath; a missing or duplicate hidden row with the same visible label is not observable.
```

yes

no

None.

#### E4

##### Promises

P2

```text
Filtered terminology lookups return the same matching answers on SQLite and on Postgres, as they did before.
```

```text
User view sees answers, not where the filter ran; whether the condition reached the database rather than being applied in memory is only visible to query capture, and only on the two providers exercised.
```

no

yes

None.

#### E5

##### Promises

P3

```text
No screen, API route, response field or usage-data event changes for the user: every terminology screen and API answer looks as it did before this change.
```

```text
Only the screens and routes captured are seen; an unexercised route or response field can change without a captured observation.
```

yes

no

None.

#### E6

##### Promises

P3

```text
The set of usage-data events a user can produce stays the same: this change adds no new event.
```

```text
Usage-data emission is seen only when the captured flows trigger it; an event fired in an uncaptured flow is not observable from the user view.
```

yes

no

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T08:22:31Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.
```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.
```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.
```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.
```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.
```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T08:22:33Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.
```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe architecture-rules TerminologyPortsArchUnitTest (dotnet test, Debug, filter Architecture + TerminologyPortsArchUnitTest): 2 of 2 passed, exit 0. Passed: No_caller_outside_the_composition_root_and_the_persistence_adapters_asks_for_the_terminology_repository; The_rule_asked_about_terminology_leaves_callers_of_other_tables_alone. Only test pass result captured; the IL scan content and dependent list were not shown in the output.
```

```text
No admitted probe in this examination captured a screen, UI label, API route, response field, DTO or usage-data event. Only the architecture-rules, backend-tests RenameLevelTest and backend-tests TerminologyStore probes ran (O1-O3). Therefore no user-visible label, route, DTO or usage-event comparison exists in the supplied capture.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T08:22:31Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.

```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).

```

### E2

unmet

#### Observations

```text
Probe backend-tests TerminologyStore (dotnet test, exit 0): 9 of 9 passed. Visible names: A_key_no_row_holds_gives_nothing; A_value_changed_on_the_row_found_by_key_is_read_back_by_the_next_reader_and_leaves_the_other_row_alone; An_empty_table_gives_an_empty_list; A_lookup_by_key_gives_the_single_row_that_filtering_all_rows_by_that_key_gives (Sqlite, Postgres); A_lookup_by_key_sends_its_key_condition_to_the_database (Sqlite, Postgres); All_rows_come_in_Id_order_whatever_the_order_they_were_inserted_in (Sqlite, Postgres). Output shows test outcomes only; no SQL text, query log or result set was shown.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.

```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).

```

### E3

unmet

#### Observations

```text
Probe backend-tests RenameLevelTest (dotnet test, Debug, exit 0): 219 of 219 passed, 0 failed, 0 skipped; 'Test Run Successful'. Visible names cover: admin rename of level one answered by Levels and Terminology; names trimmed; rename of missing level refused with nothing changed; overtaken rename refused; empty field refused naming each empty field with nothing changed; Terminology change saved whole or refused whole naming level-word clashes. Output shows test outcomes only; the level-row contents written (E3 rows, Id order, SQL) were not shown in any captured line.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.

```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).

```

### E4

unmet

#### Observations

```text
Probe backend-tests TerminologyStore (dotnet test, exit 0): 9 of 9 passed. Visible names: A_key_no_row_holds_gives_nothing; A_value_changed_on_the_row_found_by_key_is_read_back_by_the_next_reader_and_leaves_the_other_row_alone; An_empty_table_gives_an_empty_list; A_lookup_by_key_gives_the_single_row_that_filtering_all_rows_by_that_key_gives (Sqlite, Postgres); A_lookup_by_key_sends_its_key_condition_to_the_database (Sqlite, Postgres); All_rows_come_in_Id_order_whatever_the_order_they_were_inserted_in (Sqlite, Postgres). Output shows test outcomes only; no SQL text, query log or result set was shown.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.

```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).

```

### E5

unmet

#### Observations

```text
No admitted probe in this examination captured a screen, UI label, API route, response field, DTO or usage-data event. Only the architecture-rules, backend-tests RenameLevelTest and backend-tests TerminologyStore probes ran (O1-O3). Therefore no user-visible label, route, DTO or usage-event comparison exists in the supplied capture.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T08:22:32Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.

```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).

```

### E6

unmet

#### Observations

```text
No admitted probe in this examination captured a screen, UI label, API route, response field, DTO or usage-data event. Only the architecture-rules, backend-tests RenameLevelTest and backend-tests TerminologyStore probes ran (O1-O3). Therefore no user-visible label, route, DTO or usage-event comparison exists in the supplied capture.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T08:22:33Z
```

```text
The maintainer waived, on 2026-12-02, every expectation of this behaviour-free persistence move that the admitted public probes cannot observe: no probe shows which port a caller uses, the SQL sent, the row order, a live screen or API payload, or usage-data events.

```

```text
Covered by the oracle rule and the store's unit and parity tests the examiner ran (TerminologyPortsArchUnitTest 2/2, TerminologyStore 9/9 on SQLite and Postgres), by RenameLevelTest (219/219), by the whole-candidate review and by mutation (22 of 22 killed).

```
