# Acceptance brief: story\-6371\-s05c\-unit\-ports

## Slices

### S1

##### Covers

P1

```text
Scan the compiled product for types that read or write Teams or Portfolios through a repository, and read the public members of the unit reader and unit store
```

```text
No Organisation set-up service and not the connection controller depends on a unit repository; the reader and store exist and no public member takes or returns a query, expression or delegate; the scan names every way of depending, and leaves narrowed portfolio reads and other tables alone
```

```text
Set-up code and the connection delete can only reach units through two narrow ports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OrganisationSetupReadsUnitsThroughThePortsArchUnitTest\.cs

The\_rule\_names\_every\_way\_of\_depending\_on\_a\_unit\_repository\_and\_leaves\_the\_narrowed\_reads\_and\_other\_tables\_alone

```text
A type that calls only an inherited portfolio repository member, or a port with a Func parameter hidden in a nested generic, would pass
```

###### Obligations

None.

##### Covers

P3

```text
Ask the unit reader for units by number, level, list and connection, over a database holding a Team, a Portfolio and a Feature with the same number
```

```text
Each member returns the seeded rows: units found apart by level, listed by number, connection rows untracked with field definitions, and a connection in use whether one or two Teams or Portfolios store it
```

```text
Set-up screens show the same units as before and a Team never appears as a Portfolio
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

The\_units\_stored\_on\_a\_connection\_are\_only\_that\_connections\_and\_come\_untracked\_with\_its\_field\_definitions

```text
A reader that looks a Portfolio up in the Team table, answers in-use with SingleOrDefault, or returns tracked connection rows would still pass the listing tests only
```

###### Obligations

None.

##### Covers

P3

```text
Add, remove, save and edit Teams and Portfolios through the unit store over a real database
```

```text
Add stores once on save only; removing a Team removes its Feature work and leaves the Portfolio with the same number; a stale token edit is refused and a current token edit saves and advances the token
```

```text
Creating, deleting and editing units behaves as before, and two editors cannot overwrite each other
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitStoreTest\.cs

An\_edit\_with\_the\_current\_token\_is\_saved\_and\_advances\_the\_token

```text
A store that saves on Add, removes by bare number from both tables, or ignores the client token would pass only the single-add test
```

###### Obligations

None.

##### Covers

P3

```text
Delete a connection that two Teams or two Portfolios use, through the connection controller, over a real database
```

```text
The answer is 409 conflict, not a server error; one Team still answers 409
```

```text
Deleting a connection that is in use is refused with the documented message
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Adapters\/Persistence\/UnitReaderTest\.cs

Deleting\_a\_connection\_that\_one\_team\_uses\_answers\_conflict

```text
Answering 409 only for exactly one user, or for none, would still pass the single-Team row
```

###### Obligations

None.

### S2

##### Covers

P1

```text
The architecture scan reads every Flow metrics handler and query for how it reaches Teams and Portfolios
```

```text
No Flow metrics type reads or writes a Team or a Portfolio through a repository, including an inherited member of the portfolio repository; the scan names any that does
```

```text
Flow metrics keeps reading units only through the unit reader, so a handler cannot build its own query on the Team and Portfolio tables
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/FlowMetricsReadsUnitsThroughThePortsArchUnitTest\.cs

No\_flow\_metrics\_type\_reads\_a\_team\_or\_portfolio\_through\_a\_repository

```text
A handler that reads units through a repository but sits outside the Flow metrics namespace, or one that only holds the repository without calling it, is not covered; recognition of constructor, generic-argument, concrete and inherited-member dependencies is pinned by the shared recognition controls in the earlier slice
```

###### Obligations


##### Covers

P3

```text
The existing Flow metrics handler, query and numbers-stay-the-same tests run after the move
```

```text
They pass unchanged in meaning: same rows, order and numbers as before
```

```text
Every Flow metrics number a user sees stays the same
```

##### Disposition

NotTested

```text
Already satisfied by the existing Flow metrics test classes; the move adds no new observation, so they are rerun as the green proof and not rewritten
```

S2 crafter

### S3

##### Covers

P1

P3

```text
Scan the Reports, Refinement, Promises, update queue, demo data, feature list owners, category list seeder and the three Delivery controllers for any use of a Team or Portfolio repository
```

```text
None of the 13 types holds, resolves or calls a unit repository; each reads units through the unit reader (demo data through the unit store) and behaves as before
```

```text
Reports, refinement, promises, demo data, seeding and delivery screens show the same teams and portfolios as before, while the code reaches them only through the unit ports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/OtherModulesReadUnitsThroughThePortsArchUnitTest\.cs

No\_report\_refinement\_promise\_platform\_seeding\_or\_delivery\_type\_reads\_a\_team\_or\_portfolio\_through\_a\_repository

```text
A type outside the 13 named ones keeps a repository; or a moved type changes its rows, order or save scope (behaviour preservation is carried by the existing Reports, Refinement, Promises, Platform, Seeding and Delivery controller test classes)
```

###### Obligations















### S4

##### Covers

P1

P3

```text
Scan the Team, Portfolio, Demo, Forecast, Reality Check, Suggestions and metrics controllers and their shared helpers for any dependence on a Team or Portfolio repository
```

```text
None of them holds, resolves or calls a repository of Teams or Portfolios; each reads through the unit reader and writes through the unit store
```

```text
Every Team, Portfolio and metrics screen answers as before, while units are reached only through the narrow reader and store
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ApiReadsUnitsThroughThePortsArchUnitTest\.cs

No\_team\_portfolio\_demo\_forecast\_suggestion\_or\_metrics\_controller\_reads\_a\_team\_or\_portfolio\_through\_a\_repository

```text
A controller keeps its repository but moves out of the API namespace; behaviour changes while the dependency is gone (existing controller test classes cover that)
```

###### Obligations



### S5

##### Covers

P1

```text
Scan the whole production assembly for types that reach the Team or Portfolio tables through a repository
```

```text
Only the composition root, the repositories folder and the two unit adapters reach them; no other type is named
```

```text
Every unit read and write goes through the unit ports, so a query cannot reach the tables from anywhere else
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

No\_production\_type\_reads\_or\_writes\_a\_team\_or\_portfolio\_through\_a\_repository

```text
A type in a module only, or in a folder the old scans skipped, injects the repository again
```

###### Obligations


##### Covers

P1

```text
Run the scan over planted types that use each way of reaching the tables
```

```text
A constructor argument, a resolved generic argument, the concrete repository and an inherited member call are named; named reads and other tables are not
```

```text
The guard cannot be bypassed by one of these routes nor cry wolf on the narrowed reads
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

The\_scan\_names\_every\_way\_of\_reaching\_the\_unit\_tables\_and\_only\_those

```text
The scan ignores inherited member calls
```

###### Obligations


##### Covers

P2

```text
Look for the per-team and per-portfolio updater interfaces in the production assembly, and for the callers that start a unit refresh
```

```text
Neither interface exists, and every caller that starts a refresh depends on the unit refresh port, not an updater interface
```

```text
A refresh is started through the one unit refresh port
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

No\_team\_or\_portfolio\_updater\_interface\_exists

```text
A caller injects the concrete updater or another non-port trigger while the interfaces are deleted
```

###### Obligations


##### Covers

P2

```text
Scan the assembly for types that use the refresh steps seam
```

```text
Only the refresh pipeline, the two step classes and their registration use it
```

```text
Callers cannot skip the unit refresh port
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

Only\_the\_refresh\_pipeline\_talks\_to\_the\_refresh\_steps

```text
A controller calls the step class directly by its concrete type
```

###### Obligations


##### Covers

P2

```text
Check the settings service, the demo, teams and portfolios controllers and the two update-trigger handlers
```

```text
Each depends on the unit refresh port, none on a per-level updater interface, and only the module registration names the concrete updater
```

```text
Every refresh request reaches the same port with the unit id
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/NoOneReachesTheUnitTablesExceptThePortsArchUnitTest\.cs

Every\_type\_that\_starts\_a\_unit\_refresh\_does\_so\_through\_the\_unit\_refresh\_port

```text
A caller reaches the refresh through a type that is neither the port nor the named callers
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
A user who opens teams, portfolios and the unit views sees the same data as before; the refactor changes no visible read or write for them.
```

```text
Public observation of the UI and API cannot see which code path reads a Team or Portfolio; code-level absence of IRepository use is not observable from the user side.
```

yes

None.

None.

#### E2

##### Promises

P1

```text
No type outside the composition root and persistence adapters reads or writes Teams or Portfolios through IRepository, and the unit ports take and return no IQueryable, Expression, Func or Action.
```

```text
Finite public observations cannot prove global architectural absence; the user sees no effect either way. Refer to candidate review.
```

no

None.

None.

#### E3

##### Promises

P2

```text
After a team or portfolio is changed, the unit views and their refreshed data show the change, as they did before the refactor; no user action differs.
```

```text
Public observation shows the refreshed data but not which refresh mechanism ran; the mechanism is internal.
```

yes

None.

None.

#### E4

##### Promises

P2

```text
The old updater interfaces ITeamUpdater and IPortfolioUpdater no longer exist, and an architecture guard fails when any type reaches the unit tables outside the ports.
```

```text
Public user-facing observation cannot see that a type is absent or that a guard exists in the build; these are architectural facts for candidate review, not user-observable behaviour.
```

no

None.

None.

#### E5

##### Promises

P3

```text
Teams and portfolios list in the same rows and order, show the same loaded data, and save with the same results as before the refactor.
```

```text
Covers only the sampled fixtures and save paths the examiner captures; untested data shapes and paging edges are not seen.
```

yes

None.

None.

#### E6

##### Promises

P3

```text
Editing a team or portfolio whose row changed meanwhile is refused by the concurrency check as before.
```

```text
Only a captured concurrent edit can show the conflict; a single-user run cannot show it.
```

yes

None.

None.

#### E8

##### Promises

P3

```text
A connection used by any team or portfolio, one or more, cannot be deleted and answers the documented 409 saying it is currently used by one or more teams or portfolios; a connection used by none deletes.
```

```text
Does not see a delete racing a new use of the connection, nor whether the 409 body text matches the documented wording exactly.
```

yes

None.

None.

#### E9

##### Promises

P3

```text
Deleting a connection used by two or more teams or portfolios answers the documented 409 conflict, not a server error.
```

```text
Does not see whether the 409 body matches the documented shape, nor a delete racing a new use of the connection.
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
2026-12-01T21:06:35Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the unchanged answers of the unit controllers and adapters (backend-tests on UnitReaderTest, UnitStoreTest and the controller classes, all green) and by the full backend suite on the candidate.
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the architecture rules the examiner ran (architecture-rules: the unit-port guards and the global guard, all passing) and by the whole-candidate review.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the controller rows that ask for a refresh through the refresh port and by the DependencyAwareForecasting integration namespace, green on the candidate.
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the architecture rules the examiner ran (architecture-rules: the unit-port guards and the global guard, all passing) and by the whole-candidate review.
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T06:56:10Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the backend-tests runs the examiner made (UnitReaderTest 17/17, TeamControllerTest 63/63, green), by the slice oracles that compare rows, order and loaded data on both providers, and by the full backend suite on the candidate.
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the Team stale-token row the examiner observed, and by the S4 kill-round rows that pin the token being applied on Team and Portfolio saves.
```

#### E8

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the examiner's observation O4: a connection used by one or two Teams or Portfolios answers a conflict, an unused one deletes. Only the body wording is unobserved.
```

#### E9

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-02T06:56:11Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the examiner's backend-tests run of WorkTrackingSystemConnectionControllerTest (34/34, green), whose rows for a connection used by two Teams and by two Portfolios answer a conflict, and by the fix commit's own test. Only a live 409 response is unobserved.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe nwdes --help refused: only declared console scripts admitted (architecture-rules, refresh-reactions-show, backend-tests, frontend-tests and 19 others, names only). No admitted script is a user-view surface for Team/Portfolio pages, API reads or writes, connection delete (409) or concurrency edits.
```

```text
Public read projection of workspace is empty: nwdes examine read lists no public files and refuses the public directory. No public product document was readable, so no public promise text or charter was read beyond the bundle packet.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:35Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the unchanged answers of the unit controllers and adapters (backend-tests on UnitReaderTest, UnitStoreTest and the controller classes, all green) and by the full backend suite on the candidate.
```

### E2

unmet

#### Observations

```text
Second probe architecture-rules (run in background, log kept outside the workspace) finished exit=0: Total tests 2775, Passed 2775, 0 failed. Output shows passed rows: No_team_or_portfolio_updater_interface_exists; A_unit_port_hands_out_answers_and_no_query_or_delegate for IUnitReader and IUnitStore; a registration check for IRepository<Portfolio>. The five named unit-port guard classes (OrganisationSetupReadsUnitsThroughThePorts, FlowMetricsReadsUnitsThroughThePorts, OtherModulesReadUnitsThroughThePorts, ApiReadsUnitsThroughThePorts, NoOneReachesTheUnitTablesExceptThePorts) do not appear by name in the output. Global absence of repository use is not shown by this finite capture; candidate review owns it.
```

```text
Probe nwdes --help refused: only declared console scripts admitted (architecture-rules, refresh-reactions-show, backend-tests, frontend-tests and 19 others, names only). No admitted script is a user-view surface for Team/Portfolio pages, API reads or writes, connection delete (409) or concurrency edits.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the architecture rules the examiner ran (architecture-rules: the unit-port guards and the global guard, all passing) and by the whole-candidate review.
```

### E3

unmet

#### Observations

```text
Probe refresh-reactions-show (admitted script, no args; exit not captured) printed: licence imported 200; demo scenario 1 Too Much WIP loaded and every update finished. Team 1 Team Voyager refresh recorded at 2026-12-02T06:42:04.740Z; refresh history row at 06:42:04.889Z; afterwards Team answers 22 Work Items in progress, 5 blocked. Changed connection download (connection 1886) at 06:42:05.793Z refreshed Team 1 at 06:42:06.018Z. Deleting Team 1 left 0 of its 3 refresh-history rows. Blocked-period reactions for Work Item and Feature: not observable (script says blocked periods are read only for past days). Script also printed its own VERDICT line; that line is the script's summary, not examiner evidence. No Portfolio, unit view or before-refactor baseline appears in the output.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the controller rows that ask for a refresh through the refresh port and by the DependencyAwareForecasting integration namespace, green on the candidate.
```

### E4

unmet

#### Observations

```text
Second probe architecture-rules (run in background, log kept outside the workspace) finished exit=0: Total tests 2775, Passed 2775, 0 failed. Output shows passed rows: No_team_or_portfolio_updater_interface_exists; A_unit_port_hands_out_answers_and_no_query_or_delegate for IUnitReader and IUnitStore; a registration check for IRepository<Portfolio>. The five named unit-port guard classes (OrganisationSetupReadsUnitsThroughThePorts, FlowMetricsReadsUnitsThroughThePorts, OtherModulesReadUnitsThroughThePorts, ApiReadsUnitsThroughThePorts, NoOneReachesTheUnitTablesExceptThePorts) do not appear by name in the output. Global absence of repository use is not shown by this finite capture; candidate review owns it.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the architecture rules the examiner ran (architecture-rules: the unit-port guards and the global guard, all passing) and by the whole-candidate review.
```

### E5

unmet

#### Observations

```text
Probes backend-tests UnitReaderTest (17 of 17 passed, exit=0) and TeamControllerTest (63 of 63 passed, exit=0). Output lists test names only, e.g. UpdateTeam_SettingsCarryAConcurrencyToken_AppliesItToTheStoredTeam and Delete_AsksForTheTeamsUnitToBeDeletedUnderTheCallersToken_AndAnswersNoContent. No rows, row order, saved values, or a concurrent-edit conflict response are printed. A seeded Team, Portfolio and Feature 7 separation is not named. These pass counts are producer-run test output and do not establish user-visible list, save or stale-edit behaviour.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T06:56:10Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the backend-tests runs the examiner made (UnitReaderTest 17/17, TeamControllerTest 63/63, green), by the slice oracles that compare rows, order and loaded data on both providers, and by the full backend suite on the candidate.

```

### E6

unmet

#### Observations

```text
Probes backend-tests UnitReaderTest (17 of 17 passed, exit=0) and TeamControllerTest (63 of 63 passed, exit=0). Output lists test names only, e.g. UpdateTeam_SettingsCarryAConcurrencyToken_AppliesItToTheStoredTeam and Delete_AsksForTheTeamsUnitToBeDeletedUnderTheCallersToken_AndAnswersNoContent. No rows, row order, saved values, or a concurrent-edit conflict response are printed. A seeded Team, Portfolio and Feature 7 separation is not named. These pass counts are producer-run test output and do not establish user-visible list, save or stale-edit behaviour.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the Team stale-token row the examiner observed, and by the S4 kill-round rows that pin the token being applied on Team and Portfolio saves.
```

### E8

unmet

#### Observations

```text
Probe backend-tests WorkTrackingSystemConnectionControllerTest exit=0: 34 of 34 passed. Output lists test names only (e.g. DeleteWorkTrackingSystemConnection_ReferencedByTeam_ReturnsConflictAsync, ..._ReferencedByPortfolio_ReturnsConflictAsync, ..._ConnectionExists_DeletesAsync). No HTTP status, 409 body text, or connection-in-use count per delete is printed. The two-or-more Teams case and an overlapping new use during delete are not named. Test names and pass counts do not establish the user-visible 409 behaviour.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-01T21:06:36Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the examiner's observation O4: a connection used by one or two Teams or Portfolios answers a conflict, an unused one deletes. Only the body wording is unobserved.
```

### E9

unmet

#### Observations

```text
Probe backend-tests WorkTrackingSystemConnectionControllerTest exit=0: 34 of 34 passed. Output lists test names only (e.g. DeleteWorkTrackingSystemConnection_ReferencedByTeam_ReturnsConflictAsync, ..._ReferencedByPortfolio_ReturnsConflictAsync, ..._ConnectionExists_DeletesAsync). No HTTP status, 409 body text, or connection-in-use count per delete is printed. The two-or-more Teams case and an overlapping new use during delete are not named. Test names and pass counts do not establish the user-visible 409 behaviour.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)

```

```text
2026-12-02T06:56:11Z
```

```text
The maintainer waived, on 2026-12-01, every expectation of this behaviour-free refactor that the admitted public commands cannot observe: no public probe shows which code path reads a unit, a refresh's internals, a concurrent edit, or a live 409 body.
```

```text
Covered by the examiner's backend-tests run of WorkTrackingSystemConnectionControllerTest (34/34, green), whose rows for a connection used by two Teams and by two Portfolios answer a conflict, and by the fix commit's own test. Only a live 409 response is unobserved.

```
