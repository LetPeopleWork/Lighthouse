# Acceptance brief: story\-6750\-wizard\-types\-per\-level

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
For a ServiceNow connection, the create-connection wizard step Item types per level proposes exactly ServiceNow Incident on level 1 and nothing on the level above or higher levels, with one row per level the organisation has.
```

```text
Does not show proposals for the other trackers (Jira, Azure DevOps) or for an organisation with a different level count than the one exercised.
```

yes

no

None.

#### E2

##### Promises

P1

```text
For Jira and Azure DevOps the same step proposes the fixed types per level: Jira Story and Bug and Jira Epic above it; Azure DevOps User Story and Bug and Feature above it; higher levels none.
```

```text
Does not show whether the proposals are the same after a reload, or if an admin changed a proposed type before saving.
```

yes

no

None.

#### E3

##### Promises

P1

```text
After the admin saves the wizard with the types kept or changed, Connection mapping shows exactly those types for each level after Save.
```

```text
Does not show persistence across a new browser session, nor types removed from the proposal and then saved.
```

yes

no

None.

#### E4

##### Promises

P1

```text
Creating a Linear or CSV connection skips the Item types per level step entirely.
```

```text
Does not show whether a Linear or CSV connection that skipped the step is usable afterwards, only that the step is absent.
```

yes

no

None.

#### E5

##### Promises

P1

```text
While the levels load, the Item types per level step shows only a lone spinner; when the levels cannot be read it shows "Could not read the levels. Try again." with Try again and Next disabled, and Try again reloads the levels.
```

```text
Relies on forcing a slow or failing read; does not show timing of the transition from spinner to content, nor a late answer landing after a retry.
```

yes

yes

None.

#### E6

##### Promises

P2

```text
In the Levels table of Organization, a level that no connection maps shows the marker "not set up yet" with a link "Set up in Connection mapping" that opens Connection mapping.
```

```text
Does not show the marker when several connections exist or when a mapping is removed without reloading the table.
```

yes

no

None.

#### E7

##### Promises

P2

```text
A level mapped on a connection shows no marker in the Levels table.
```

```text
Does not show a level mapped on a second connection with a different tracker, nor the state after its mapping is deleted.
```

yes

no

None.

#### E8

##### Promises

P2

```text
The Levels table shows no marker while the mapping is loading, shows "Could not read" with Try again when the mapping cannot be read, and never shows "not set up yet" during loading or failure.
```

```text
Relies on forcing a slow or failing mapping read; does not show whether Try again recovers the table or a late answer overwrites a retry.
```

yes

yes

None.

### Waivers

None.

## Charter

None.

## Examination

None.
