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


### S3

##### Covers

P1

P2

```text
Scan every production type for a dependence on the generic repository of work tracking connections
```

```text
Only start-up, the Tracker integration connection adapters and the connection repository class hold it; no other type is named
```

```text
No part of the product can reach the connection table except through the reader and store ports
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest\.cs

No\_production\_type\_outside\_start\_up\_and\_the\_connection\_adapters\_reaches\_connections\_through\_a\_repository

```text
A guard that also allows every persistence adapter of another module, or a whole repository namespace, would stay green; the next row proves it does not
```

###### Obligations



##### Covers

P2

```text
Scan the test assembly, holding one type per way of depending, one in another module's persistence adapters, one in the repository namespace, one in the Tracker integration adapters and one bystander of another table
```

```text
Constructor, field, method-body, other-module-adapter and repository-namespace holders are named; the Tracker integration adapter holder and the bystander are not
```

```text
A new reader of the connection table cannot hide in any namespace or in another module's adapters
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/NoOneReachesTheConnectionTableExceptThePortsArchUnitTest\.cs

The\_scan\_names\_each\_way\_of\_depending\_in\_any\_namespace\_including\_another\_modules\_adapters\_and\_spares\_the\_allowed\_homes

```text
A scan that allows every module's persistence adapters, or names every repository user regardless of table, would fail
```

###### Obligations


##### Covers

P1

P3

```text
Add a new connection with one plain and one secret option through the store, then save
```

```text
The connection is stored with a generated id, the secret option encrypted, the plain option unchanged
```

```text
A connection an admin creates is kept, with its secret protected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionStoreTest\.cs

A\_new\_connection\_is\_stored\_with\_an\_id\_and\_its\_secret\_encrypted\_when\_the\_changes\_are\_saved

```text
A SaveChanges that stores nothing, or stores the secret option in plain text, would fail; a store that encrypts every option would fail on the plain option
```

###### Obligations

None.

##### Covers

P3

```text
Find and list connections over seeded sets of 0 to 15 connections, including one with a secret option, one with no options and an id nobody holds
```

```text
Each answer equals what was stored
```

```text
Callers get the same connection data as before
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/TrackerIntegration\/Adapters\/Persistence\/ConnectionReaderTest\.cs

Finding\_and\_asking\_after\_any\_stored\_connection\_answers\_what\_was\_stored\_over\_seeded\_sets

```text
A reader that drops options of a secret connection would still pass a single plain example
```

###### Obligations





##### Covers

P1

```text
Scan the Organisation set-up group and the single-connection controller for repository dependents
```

```text
No dependent is listed
```

```text
Set-up cannot reach the whole connection table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

No\_set\_up\_service\_reads\_or\_writes\_a\_connection\_through\_a\_repository

```text
A set-up type holding the repository through a property only
```

###### Obligations


##### Covers

P1

```text
Scan the five reader-only services for repository dependents
```

```text
None of the five is listed
```

```text
Health, OAuth, the updater and backfills read through the reader
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/ReadersOutsideSetUpUseTheConnectionReaderArchUnitTest\.cs

A\_service\_that\_only\_reads\_connections\_does\_not\_reach\_them\_through\_a\_repository

```text
A sixth reader-only type keeping the repository
```

###### Obligations


##### Covers

P2

```text
Scan the test assembly for fixtures depending in each way
```

```text
Constructor, field and method-body dependents named; bystander not
```

```text
The rule sees every way of reaching the connection table
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

The\_rule\_names\_every\_way\_of\_depending\_on\_the\_connection\_repository\_and\_leaves\_other\_tables\_alone

```text
A rule that ignores generic arguments in method bodies
```

###### Obligations


##### Covers

P1

```text
Read the public members of both connection ports from metadata
```

```text
Each port exists, has members and none mentions a query, expression or delegate
```

```text
Callers receive answers, never a query to build on
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ConnectionPorts\/SetUpAndTheConnectionControllerUseTheConnectionPortsArchUnitTest\.cs

A\_connection\_port\_exists\_and\_hands\_out\_answers\_and\_no\_query\_or\_delegate

```text
A port member taking a Func condition on a later-added member
```

###### Obligations



##### Covers

P3

```text
Save a connection edit with a stale token, then with the current token, and save a changed secret
```

```text
Stale refused and row unchanged; current accepted and token advances; secret stored encrypted
```

```text
Edits keep their conflict protection and secrets stay protected
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Modules\/OrganisationSetup\/Application\/Connections\/ConnectionSaveAtThePortTest\.cs

An\_edit\_against\_a\_token\_that\_is\_no\_longer\_the\_stored\_one\_is\_refused\_and\_changes\_nothing

```text
A save that always applies the token would pass the current-token case alone
```

###### Obligations




##### Covers

P1

P3

```text
An administrator creates a connection through the connections route with a credential, then lists the connections
```

```text
The connection is stored and listed, and the credential is never handed back
```

```text
A connection created in the settings page is kept and its secret stays hidden
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowConnectionAcceptanceTest\.cs

TheCredentialAnAdministratorEnters\_IsNeverHandedBackToTheBrowser

```text
A create that stores nothing or a list that drops the new connection would fail
```

###### Obligations

None.

##### Covers

P1

P3

```text
A system administrator reads one connection by its id
```

```text
200 with the connection and its secrets blanked
```

```text
The single connection page shows the stored connection without secrets
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S2\_ConnectionListPayloadShapeTests\.cs

S2\_SystemAdmin\_GetSingleConnection\_Returns200WithSecretsBlanked

```text
A lookup that finds another connection or returns secrets would fail
```

###### Obligations

None.

##### Covers

P1

P3

```text
A system administrator lists every connection
```

```text
200 with the full list and secrets blanked
```

```text
The connections list shows every stored connection without secrets
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Security\/S2\_ConnectionListPayloadShapeTests\.cs

S2\_SystemAdmin\_GetFullList\_Returns200WithFullDtoAndSecretsBlanked

```text
A list that drops a connection or loses its options would fail
```

###### Obligations

None.

##### Covers

P1

P3

```text
An administrator saves an edit to a connection whose body still carries who uses it
```

```text
The edit is saved and answered without the usage
```

```text
An edited connection keeps the edit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConnectionSecretStatePayloadTests\.cs

UpdateConnection\_BodyStillCarriesWhoUsesIt\_SavesAndAnswersWithoutIt

```text
An update that saves nothing would fail
```

###### Obligations

None.

##### Covers

P1

P3

```text
An administrator asks a connection to an unreachable instance for its boards
```

```text
The answer says why the boards cannot be read
```

```text
The board picker explains the failure instead of faulting
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowConnectionAcceptanceTest\.cs

AnAdministratorAskingAServiceNowConnectionForItsBoards\_IsToldWhyRatherThanShownAFault

```text
A wizard that cannot find the connection would answer differently
```

###### Obligations

None.

##### Covers

P1

P3

```text
A system administrator creates a new Team that sends no parent source on a connection with a default
```

```text
The Team follows the connection's default list
```

```text
A new Team starts on what its connection says
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/OrderedParentSources\/ParentSourcesSettingsApiIntegrationTest\.cs

A\_new\_Team\_that\_sends\_no\_source\_follows\_the\_connections\_list

```text
A create that does not read its connection would start the Team without the default
```

###### Obligations

None.

##### Covers

P1

P3

```text
A flow coach validates the settings of a Team on a stored connection
```

```text
The settings are reported good
```

```text
A Team page validates against the stored connection
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ServiceNowTeamSyncAcceptanceTest\.cs

AFlowCoachPointingATeamAtTheirOwnServiceNowQuery\_IsToldTheirSettingsAreGood

```text
A validate that finds no connection would refuse
```

###### Obligations

None.

##### Covers

P1

P3

```text
A Team save names a field its connection does not have
```

```text
400 team-field-not-on-connection and nothing is saved
```

```text
A Team cannot name a field its connection lacks
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/API\/Integration\/ConfigureOncePerConnection\/Slice05bReferencedFieldsAndOlderPayloadsScenarios\.cs

A\_Team\_cannot\_name\_a\_field\_its\_connection\_does\_not\_have

```text
A refusal that reads no connection would let the field through
```

###### Obligations

None.

##### Covers

P1

P3

```text
A System Admin creates a Portfolio naming a size field its connection holds
```

```text
200 and the new Portfolio carries that field, stored once
```

```text
A new Portfolio keeps the field the admin chose
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/NewPortfolioOnItsConnectionWireContractTest\.cs

A\_new\_Portfolio\_that\_names\_a\_size\_field\_of\_its\_connection\_is\_created\_with\_that\_field

```text
A create that looks up no connection fields would refuse a field the connection holds
```

###### Obligations

None.

##### Covers

P1

P3

```text
A System Admin creates a Portfolio naming a size field its connection does not have
```

```text
400 portfolio-field-not-on-connection and no Portfolio is stored
```

```text
A Portfolio cannot name a field its connection lacks
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/NewPortfolioOnItsConnectionWireContractTest\.cs

A\_new\_Portfolio\_that\_names\_a\_size\_field\_its\_connection\_does\_not\_have\_is\_refused\_and\_stores\_nothing

```text
A refusal that reads no connection would store the Portfolio
```

###### Obligations

None.

##### Covers

P1

P3

```text
Load a demo scenario on an installation that already stores two connections
```

```text
Only the one demo connection remains and both earlier connections are gone
```

```text
Loading demo data replaces the installation's connections
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Platform\/DemoData\/LoadingDemoDataReplacesTheStoredConnectionsTest\.cs

Loading\_a\_demo\_scenario\_leaves\_only\_the\_demo\_connection\_where\_two\_other\_connections\_were\_stored

```text
A load that adds the demo connection without removing the others, or removes without saving, would leave the wrong rows
```

###### Obligations

None.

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

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-03T19:53:10Z
```

```text
No declared examine command exposes which production types depend on the connection repository, or the rows, options, tokens and stored secrets a connection read or save handles; the architecture-rules probe ran past the 120-second shell limit with no result line (O1), and no connection-facing command or public document is admitted (O2, O3). The gap is the probe surface, not the behaviour. Waived under the maintainer's standing decision of 2026-12-02 for the Stories of Epic 6507.
```

```text
NoOneReachesTheConnectionTableExceptThePortsArchUnitTest scans the whole production assembly and names every type outside Program, Tracker integration's persistence adapters and the connection repository class that depends on IRepository<WorkTrackingSystemConnection>; it was RED on the six S3 consumers before the craft and is GREEN now; the per-slice guards of S1 and S2 cover their groups; whole-candidate review accepted at 0b51fd601 (Architecture namespace 2794 passed).
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-03T19:53:10Z
```

```text
No declared examine command exposes which production types depend on the connection repository, or the rows, options, tokens and stored secrets a connection read or save handles; the architecture-rules probe ran past the 120-second shell limit with no result line (O1), and no connection-facing command or public document is admitted (O2, O3). The gap is the probe surface, not the behaviour. Waived under the maintainer's standing decision of 2026-12-02 for the Stories of Epic 6507.
```

```text
The guard's own fixture test proves the scan names a constructor, field and method-body dependent in any namespace, including another module's persistence adapters, and spares only the allowed homes; the oracle review probed it RED-capable; whole-candidate review accepted.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-03T19:53:10Z
```

```text
No declared examine command exposes which production types depend on the connection repository, or the rows, options, tokens and stored secrets a connection read or save handles; the architecture-rules probe ran past the 120-second shell limit with no result line (O1), and no connection-facing command or public document is admitted (O2, O3). The gap is the probe surface, not the behaviour. Waived under the maintainer's standing decision of 2026-12-02 for the Stories of Epic 6507.
```

```text
ConnectionReaderTest (seeded reader sets: same rows, order, options), ConnectionStoreTest (update, remove, add with the secret stored encrypted and a generated id), ConnectionSaveAtThePortTest (stale and current concurrency token, secrets encrypted on save), the bound host specs for the connections, wizards, Team and Portfolio controllers, and LoadingDemoDataReplacesTheStoredConnectionsTest all pass; full filtered dotnet test green at the S3 push (17714 passed); whole-candidate review accepted.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
Probe 'architecture-rules' (declared console script, no args) via nwdes examine probe: exit 137, output truncated at 8 MB at the 120 s limit; no pass/fail line captured; result unreadable.
```

```text
nwdes examine read --workspace W docs refused: public projection empty (public/ and scratch/ dirs hold no files); no public document readable.
```

```text
nwdes examine probe -- nwdes --help refused: only declared console scripts admitted; admitted set holds no connection-reader, connection-store or connection-save command (admitted: architecture-rules, backend-tests, workitems-edge-show and others, none named for connections).
```

observation_gap

#### Waiver

None.

### E2

unmet

#### Observations

```text
Probe 'architecture-rules' (declared console script, no args) via nwdes examine probe: exit 137, output truncated at 8 MB at the 120 s limit; no pass/fail line captured; result unreadable.
```

observation_gap

#### Waiver

None.

### E3

unmet

#### Observations

```text
nwdes examine read --workspace W docs refused: public projection empty (public/ and scratch/ dirs hold no files); no public document readable.
```

```text
nwdes examine probe -- nwdes --help refused: only declared console scripts admitted; admitted set holds no connection-reader, connection-store or connection-save command (admitted: architecture-rules, backend-tests, workitems-edge-show and others, none named for connections).
```

observation_gap

#### Waiver

None.
