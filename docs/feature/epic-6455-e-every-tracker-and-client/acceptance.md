# Acceptance brief: epic\-6455\-e\-every\-tracker\-and\-client

## Slices

### S1

##### Covers

P1

```text
On an instance with ten levels, an admin opens Connection mapping for a ServiceNow, a Linear, a Jira, an Azure DevOps or a CSV connection
```

```text
ServiceNow lists the Team level only, Linear the Team level and the level above it, Jira, Azure DevOps and CSV all ten levels, in place order
```

```text
The admin is offered only the levels the tracker can fill
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

Connection\_mapping\_lists\_only\_the\_levels\_the\_connection\_can\_fill

```text
a reach that stops at a fixed depth deeper than ten levels for Jira, Azure DevOps or CSV
```

###### Obligations




##### Covers

P1

```text
On three levels, an admin adds a type to the second or third level of a ServiceNow connection, removes one from its second level, adds to a level the instance does not hold, or adds to the third level of a Linear connection
```

```text
The three ServiceNow writes on levels it cannot fill answer level not filled by connector; the level not held answers level not found; Linear answers that it uses no item types; none changes the stored mapping
```

```text
A write on a level the tracker cannot fill is refused and nothing is stored
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

A\_refused\_mapping\_write\_stores\_nothing

```text
a refusal whose words do not name the tracker or its highest level, which the wire row pins instead
```

###### Obligations

None.

##### Covers

P1

```text
On three levels, an admin adds a type to the Team level of a ServiceNow connection and to the third level of a Jira connection
```

```text
Both writes are done
```

```text
Levels the tracker fills stay writable
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

A\_mapping\_write\_on\_a\_level\_the\_connection\_fills\_is\_done

```text
a refusal applied wrongly to Azure DevOps or CSV on the third level
```

###### Obligations

None.

##### Covers

P1

```text
On three levels, a mapping with types on all three levels is copied onto a second ServiceNow or a second Jira connection
```

```text
The copy is done; the ServiceNow target stores rows on the Team level only, the Jira target on all three levels
```

```text
A copy carries only the levels the target can fill
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

Copying\_a\_mapping\_carries\_only\_the\_levels\_the\_target\_fills

```text
a wrong narrowing for Linear targets, which refuse every copy before reach is asked
```

###### Obligations

None.

##### Covers

P1

```text
On three levels, a new ServiceNow, Jira, Azure DevOps or CSV connection gets its first type on the Team level
```

```text
ServiceNow stores rows on the Team level only; the others on the Team level and the level above it
```

```text
A new connection keeps its default types only on levels it can fill
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

A\_new\_connection\_stores\_its\_defaults\_only\_on\_levels\_it\_fills

```text
wrong Linear defaults, since Linear takes no write and its defaults are never stored
```

###### Obligations



##### Covers

P2

```text
An instance with a ServiceNow and a Jira connection, each read by one Team, starts for the first time and builds its levels
```

```text
ServiceNow stores rows on the Team level only; Jira on the Team level and the level above
```

```text
After the upgrade ServiceNow keeps no row above the Teams
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

The\_first\_start\_stores\_a\_ServiceNow\_connection\_on\_the\_Team\_level\_only

```text
an upgrade that writes the row and a sweep that deletes it within the same start
```

###### Obligations


##### Covers

P2

```text
On three levels, rows were written directly on the second level of a ServiceNow connection and on all three levels of a Linear and a Jira connection; the instance starts again
```

```text
ServiceNow keeps the Team level row only, Linear the first two, Jira all three
```

```text
Stored rows on levels a connection cannot fill are gone after a start, the others stay
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

A\_start\_deletes\_the\_rows\_on\_levels\_a\_connection\_cannot\_fill\_and\_keeps\_the\_others

```text
a sweep that also deletes rows on levels the instance no longer holds
```

###### Obligations


##### Covers

P2

```text
The same rows, after one start has swept them, and the instance starts again
```

```text
ServiceNow keeps the Team level row only, Linear the first two, Jira all three
```

```text
A second start deletes nothing more
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

A\_second\_start\_deletes\_nothing\_more

```text
a sweep that goes wrong only on a third start
```

###### Obligations



##### Covers

P2

```text
With a ServiceNow and a Linear connection only, the third level is removed, a Linear row is left on it, and a level is added on top again
```

```text
The add is done; the level comes back on place 3 and the Linear connection keeps rows on its first two levels only
```

```text
Adding a level nobody can fill is allowed and leaves no row out of reach
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

Adding\_a\_level\_no\_connection\_can\_fill\_is\_done\_and\_deletes\_the\_rows\_now\_out\_of\_reach

```text
a sweep that runs only after an add right above the Teams, which the product cannot do while a level above exists
```

###### Obligations


##### Covers

P2

```text
On three levels, a ServiceNow row was written on the second level and a Jira connection holds the first two; the empty top level is removed
```

```text
The removal is done; ServiceNow keeps the Team level row only, Jira both rows
```

```text
A level removal leaves no row on a level the connection cannot fill
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/ConnectionsFillOnlyTheirLevelsTest\.cs

Removing\_a\_level\_deletes\_the\_rows\_on\_levels\_a\_connection\_cannot\_fill

```text
a sweep after removal that skips connections without units
```

###### Obligations

None.

##### Covers

P1

```text
Over the wire, a System Admin adds a type to level 2 of a new ServiceNow connection
```

```text
A client error with code level-not-filled-by-connector whose words name ServiceNow and the Team level
```

```text
The admin and the clients learn the write was refused, why, and which level the tracker reaches
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/ConnectionMappingWireContractTest\.cs

Adding\_a\_type\_to\_a\_level\_a\_ServiceNow\_connection\_cannot\_fill\_is\_refused\_naming\_the\_tracker\_and\_its\_highest\_level

```text
any 4xx status, since the design names no status for this refusal
```

###### Obligations

None.

##### Covers

P1

```text
The architecture check of published context contracts runs over the backend
```

```text
Level reach is a published shape of tracker integration, reached by organisation setup only through its contracts
```

```text
One owner answers which levels a tracker fills
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Architecture\/ContextContractsMembershipArchUnitTest\.cs

ContextContractsMembershipArchUnitTest

```text
the shape missing until the crafter creates and lists it
```

###### Obligations


### S2

##### Covers

P3

```text
An admin creates an upper unit on the third level with a ServiceNow, Linear, Jira, Azure DevOps or CSV connection, and on the second level
```

```text
Creating is refused as level not filled by the connection exactly when the tracker cannot fill the level (ServiceNow on levels 2 and 3, Linear on level 3) and nothing is saved; every other pairing is saved
```

```text
An admin cannot attach a connection to a unit on a level the connection cannot fill
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsTakeOnlyConnectionsThatFillTheirLevelTest\.cs

Creating\_an\_upper\_unit\_is\_refused\_exactly\_when\_its\_connection\_cannot\_fill\_its\_level

```text
Only ServiceNow is refused, or Linear is refused on level 2, or the unit is stored before the refusal
```

###### Obligations




##### Covers

P3

```text
An admin creates a leaf unit with each of the five trackers
```

```text
Every tracker is accepted on the leaf level
```

```text
Every connection stays usable for a leaf unit
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsTakeOnlyConnectionsThatFillTheirLevelTest\.cs

Creating\_a\_leaf\_unit\_is\_accepted\_whatever\_the\_tracker

```text
The refusal is applied to the leaf level too, only when ServiceNow is tested alone
```

###### Obligations


##### Covers

P3

```text
An admin changes a place-3 Jira unit to a ServiceNow, a Linear or a second Jira connection
```

```text
ServiceNow and Linear are refused as level not filled by the connection and the unit keeps its Jira connection; the second Jira connection is saved
```

```text
A connection change to one that cannot fill the level is refused and changes nothing
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/UnitsTakeOnlyConnectionsThatFillTheirLevelTest\.cs

Changing\_the\_connection\_of\_an\_upper\_unit\_is\_refused\_exactly\_when\_the\_new\_one\_cannot\_fill\_its\_level

```text
Only create is checked and a save is not, or the unit moves before the refusal
```

###### Obligations


##### Covers

P3

```text
The create form of an upper unit on level 3 and on level 2 is opened with Jira, Azure DevOps, Linear and ServiceNow connections
```

```text
Level 3 lists Jira and Azure DevOps only; level 2 also lists Linear but never ServiceNow
```

```text
The admin sees only connections that can fill the level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

lists only the connections that can fill the level of the unit being created

```text
The list is filtered by tracker name instead of reach, or only level 3 is filtered
```

###### Obligations


##### Covers

P3

```text
The connection list of the create wizard is filtered by level on the hook, from level 1 to 3
```

```text
Level 1 lists all connections, level 2 drops ServiceNow, level 3 keeps Jira only
```

```text
The admin sees only connections that can fill the level
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/hooks\/useCreateWizard\.test\.ts

the connections that can fill the level

```text
Place 1 is filtered like the others
```

###### Obligations


##### Covers

P3

```text
The create form on level 3 with only Linear and ServiceNow configured, then with only Linear
```

```text
It says no connection can fill the Program level, names what the configured trackers fill in the level words, points to Settings > Connections, and names no tracker that is not configured
```

```text
An empty list says why
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

says no connection can fill the level\, what each configured tracker fills and where to add one

```text
A fixed text naming ServiceNow whatever is configured
```

###### Obligations


##### Covers

P3

```text
The connection load fails on the create form
```

```text
The form shows Could not load the connections. Reload the page to try again. and not the no-connection-can-fill text
```

```text
A failed load says so instead of an empty list
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

says the connections could not be loaded instead of showing an empty list

```text
The failure is only logged and the list stays empty
```

###### Obligations


##### Covers

P3

```text
An existing upper unit on level 3 is edited with Jira, Azure DevOps, Linear and ServiceNow connections configured, and the connection picker is opened
```

```text
The picker lists Jira and Azure DevOps and shows neither Linear nor ServiceNow
```

```text
The connection picker of an edit form offers only fillable connections
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

offers an existing unit\'s edit form only the connections that can fill its level

```text
The picker ignores the filtered list the page hands it
```

###### Obligations


##### Covers

P3

```text
An existing upper unit on level 3 is edited and the connection list fails to load
```

```text
The form shows Could not load the connections. Reload the page to try again. and no connection picker
```

```text
A failed load on the edit form says so instead of an empty list
```

##### Disposition

Tested

Lighthouse\.Frontend\/src\/pages\/Portfolios\/Edit\/EditUpperUnit\.test\.tsx

says the connections could not be loaded on an existing unit\'s edit form instead of showing an empty list

```text
The edit form shows a generic error or an empty picker
```

###### Obligations


##### Covers

P3

```text
An admin creates an upper unit on level 3 with a Linear connection over the API
```

```text
409 Conflict with code level-not-filled-by-connection and no unit is stored
```

```text
The admin and the clients are told the connection cannot fill the level, and nothing is saved
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitsOnLevelsTheirConnectionCannotFillWireContractTest\.cs

Creating\_an\_upper\_unit\_on\_a\_level\_its\_connection\_cannot\_fill\_is\_answered\_409\_and\_stores\_nothing

```text
The refusal is answered 400 or without its code
```

###### Obligations


##### Covers

P3

```text
A level-3 Jira unit is changed to a Linear connection over the API
```

```text
409 Conflict with code level-not-filled-by-connection and the unit stays on Jira
```

```text
A refused connection change leaves the unit as it was
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Contracts\/UnitsOnLevelsTheirConnectionCannotFillWireContractTest\.cs

Changing\_an\_upper\_units\_connection\_to\_one\_that\_cannot\_fill\_its\_level\_is\_answered\_409\_and\_keeps\_its\_connection

```text
Only the create route refuses
```

###### Obligations


### S3

##### Covers

P4

```text
One CSV file with Work Item, Feature and Release rows linked by Parent Reference Id is loaded into a Squad unit, an Initiative unit and a third-level unit, all three are refreshed, and the third-level unit's items and their children are read
```

```text
The third-level unit holds only the two Release rows; the first Release lists its Feature as child and that Feature lists the two Work Items of the Squad unit
```

```text
A CSV unit on the third level shows its own rows, and each row opens to the items below it
```

##### Disposition

Tested

Lighthouse\.Backend\/Lighthouse\.Backend\.Tests\/Acceptance\/OneStructure\/CsvItemsOnEveryLevelTest\.cs

A\_third\_level\_unit\_reads\_only\_the\_rows\_of\_its\_level\_and\_every\_row\_rolls\_up\_what\_names\_it\_as\_parent

```text
a unit that also reads rows of other levels but still lists the expected ones
```

###### Obligations


## Expectations

### Rows

#### E1

##### Promises

P1

```text
In Organization > Connection mapping, a ServiceNow connection shows only the Team level, a Linear connection only the first two levels, and a Jira, Azure DevOps or CSV connection every level.
```

```text
A test of one tracker or level count can pass while another tracker shows a wrong level, or while a custom number of levels is mishandled.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
Adding, removing or copying item types on a level the connection cannot fill is refused with a message naming the tracker and the highest level it fills.
```

```text
The oracle may check refusal but not that the message names the right tracker and level, nor all three operations (add, remove, copy).
```

None.

None.

None.

#### E3

##### Promises

P1

```text
A newly created connection stores default item types only on the levels its tracker can fill (for example, none above Team for ServiceNow).
```

```text
A user cannot see stored defaults directly; the oracle may miss a level or tracker, or only check creation by one path.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
Mapping rows already stored on a level a connection cannot fill disappear without any message or error, after an upgrade/start-up and after a level is added or removed; rows on fillable levels stay.
```

```text
Silent deletion is hard to tell from lost data; the oracle may not show that valid rows survive or that no warning appears.
```

None.

None.

None.

#### E5

##### Promises

P2

```text
A level can still be added when no connection can fill it; the add is not refused.
```

```text
The oracle may only cover cases where some connection can fill the new level.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
The create form of a unit on a level, and the connection picker in a unit's edit form, list only connections whose tracker can fill that level.
```

```text
Lists may be checked for one level only; edit-form picker may differ from create form; current connection of an existing unit may be hidden.
```

None.

None.

None.

#### E7

##### Promises

P3

```text
The server refuses creating a unit, or changing its connection, to a connection that cannot fill the unit's level, and the user sees the refusal.
```

```text
UI filtering can pass while a direct request still succeeds; the oracle may not cover the connection-change path.
```

None.

None.

None.

#### E8

##### Promises

P3

```text
When no connection can fill the level, the form says so, names what the configured trackers fill, and points to Settings > Connections.
```

```text
Wording and the tracker list could be checked only for one configuration; the pointer may not be visible or navigable.
```

None.

None.

None.

#### E9

##### Promises

P3

```text
When the connection list cannot be loaded, the form shows exactly 'Could not load the connections. Reload the page to try again.' rather than an empty list or the no-connection message.
```

```text
A failing load may be confused with an empty list; slow-connection loading state is not covered by the promise.
```

None.

None.

None.

#### E10

##### Promises

P4

```text
A CSV connection can supply items of any level: a unit on any level above Teams reads the CSV rows whose type its level maps, and each row finds its parent via the Parent Reference Id column.
```

```text
Tests may cover two levels only; deeper levels and mixed types in one file may break.
```

None.

None.

None.

#### E11

##### Promises

P4

```text
On every level, the items of the level below roll up into their parent unit (for example progress/counts), for CSV data with more than two levels.
```

```text
Roll-up correctness across three or more levels is an end-to-end numeric result that a single-level check does not see.
```

None.

None.

None.

#### E12

##### Promises

P4

```text
The CSV documentation explains this for any number of levels, using the configured terminology names rather than fixed words.
```

```text
Docs can be checked for presence but not for correctness with a renamed terminology or more than two levels.
```

None.

None.

None.

### Waivers

#### E1

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:33Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E2

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:33Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E3

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:33Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E4

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E5

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E6

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E7

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E8

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E9

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E10

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

#### E11

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

## Charter

None.

## Examination

### E1

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:33Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E2

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:33Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E3

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:33Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E4

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E5

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E6

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E7

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:34Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E8

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E9

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E10

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E11

unmet

#### Observations

```text
The examination workspace public/ and scratch/ are empty and nwdes examine probe admits only test-runner and comparison scripts; no admitted probe reaches a running Lighthouse app (UI, API or CSV import). I therefore captured no observation of mapping levels, refusals, defaults, silent deletion, pickers, empty or failure texts, or CSV roll-up.
```

observation_gap

#### Waiver

```text
Benjamin Huser-Berta (maintainer)
```

```text
2026-12-20T12:07:35Z
```

```text
Observation gap: no admitted examine probe runs the app or reads the mapping, connection or unit endpoints; waived by the maintainer on 2026-12-20.
```

```text
Approved public oracles (S1 ConnectionsFillOnlyTheirLevelsTest + ConnectionMappingWireContractTest 409; S2 UnitsTakeOnlyConnectionsThatFillTheirLevelTest, UnitsOnLevelsTheirConnectionCannotFillWireContractTest 409, useCreateWizard and EditUpperUnit rows; S3 CsvItemsOnEveryLevelTest), E2E UnitOnAnyLevel/csv/PortfolioEdit/DeliverySourcePicker green, CI E2E on SQLite and Postgres green, and the maintainer's own hand check of S1 (mapping tab) and S2 (create and edit pickers) in a running instance.
```

### E12

met

#### Observations

```text
Read docs/concepts/worktrackingsystems/csv.md in the checkout: sections 'Items on Any Number of Levels' and 'Example with three levels' explain one type per level via Connection mapping, Parent Reference Id naming the parent one level up, same file for every level, roll-up on every level, and link to Settings > Structure & terms for level names. Type values such as Work Item, Feature, Release are literal CSV values.
```
