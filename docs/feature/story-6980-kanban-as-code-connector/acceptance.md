# Acceptance brief: story\-6980\-kanban\-as\-code\-connector

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
A System Admin picks 'Kanban as Code (git Repo)' like any other tracker, enters name, https repository address, optional branch and optional access token, validates and saves. A repository that needs a token and one that needs none both connect; an empty branch reads the default branch and a named branch reads that branch.
```

```text
Real GitHub, GitLab and Azure DevOps hosts and tokens are not tried; only a git server on the same machine.
```

None.

None.

None.

#### E2

##### Promises

P1

```text
When a repository cannot be used, the connection check or the workflow picker says why in the confirmed plain words: not found or no access; no workflow file; SHA-256 format; invalid workflow file with its name and the reason. A missing branch or unreachable address also gets a readable reason, never a generic or technical error.
```

```text
Wording that real hosts would provoke, and failure causes nobody listed, are not seen.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
On a unit of the lowest level the user picks a workflow file in 'Select Workflow' (with the usual spinner while loading), sees its states grouped as To do, Doing and Done, confirms, and the unit has exactly those states.
```

```text
Does not see what happens when the workflow file is edited after it was picked.
```

None.

None.

None.

#### E4

##### Promises

P2

```text
After a refresh that unit shows the repository's cards, and cycle time, throughput, work item age and WIP match what the cards' own state moves and dates give by hand.
```

```text
A small hand-made repository does not show every history shape, such as reopened cards or moves on day boundaries in other time zones.
```

None.

None.

None.

#### E5

##### Promises

P3

```text
A card deleted from the repository is gone from Lighthouse after the next successful refresh, and all other items stay unchanged.
```

```text
Does not see renamed or moved cards beyond what one deletion shows.
```

None.

None.

None.

#### E6

##### Promises

P3

```text
When a refresh cannot read the repository completely and validly (server stopped, access refused, broken workflow file, cut-off transfer), every stored item and its numbers stay as before and the refresh history shows the failure.
```

```text
Only the failure kinds produced on the local server are seen; a silent or half-answering real host may behave differently.
```

None.

None.

None.

#### E7

##### Promises

P4

```text
Without Preview__KanbanAsCode on, a new connection cannot choose Kanban as Code in the app or through the API; with it on, it can.
```

```text
Does not see whether documentation or other screens mention the hidden tracker.
```

None.

None.

None.

#### E8

##### Promises

P4

```text
A connection and its units created while Preview__KanbanAsCode was on can still be opened, validated and refreshed after the server restarts with it off.
```

```text
Upgrades between released versions with the setting off are not seen.
```

None.

yes

None.

#### E9

##### Promises

P5

```text
The access token goes only to the host in the repository address and only over https: an http address is refused without the token being sent, and a redirect to another host or to http delivers no token there.
```

```text
Sees only the hosts the examiner runs; proxies and real host redirects are not tried.
```

None.

None.

None.

#### E10

##### Promises

P5

```text
The access token never appears in server logs, error messages, refresh history, or any GraphQL or REST answer, after successful and after failed attempts.
```

```text
A search of observed output cannot prove the token is absent from every log level or unprovoked error.
```

None.

None.

None.

#### E11

##### Promises

P6

```text
A unit on a level above, reading the same repository, shows its cards, links each to the lower-level cards that name it as parent, counts their progress and gives forecasts for them.
```

```text
Forecast accuracy and deeper hierarchies than the levels set up are not judged.
```

None.

None.

None.

#### E12

##### Promises

P7

P3

```text
After a refresh the refresh history says how many cards could not be read and names each with its reason (for example status differs from its last move, or no title). The other cards still load, and an item already stored whose card is now unreadable is not removed.
```

```text
Only the kinds of broken card the examiner makes are seen.
```

None.

None.

None.

#### E13

##### Promises

P8

```text
For the same items with the same dates, the cards give the same cycle time, throughput, age and WIP as another source of those items in Lighthouse, and any difference from Azure DevOps is explained in a place the user can read.
```

```text
No live Azure DevOps comparison is made; the maintainer does that at the end of the Epic.
```

None.

None.

None.

#### E14

##### Promises

P9

```text
With 'Keep a local copy' ticked, a first refresh shows the same items and numbers as without it, and later refreshes show new and changed cards while the git server sees only the new data being fetched.
```

```text
Gain in time or size on a truly large repository, and disk use over long periods, are not seen.
```

None.

None.

None.

#### E15

##### Promises

P3

```text
A card moved to a state the unit does not list leaves that unit at the next refresh, as with other trackers, and once the state is listed it comes back with its history, so its dates and cycle time are those of its moves.
```

```text
One or two such states are tried; renamed states and long stays outside the unit are not seen.
```

None.

None.

None.

#### E16

##### Promises

P4

```text
With Preview__KanbanAsCode off, an existing connection can still be opened, checked and edited in the app, showing its sign-in fields (access, repository address, branch, access token), and the saved change holds.
```

```text
Editing through the API and every combination of fields are not seen.
```

None.

yes

None.

### Waivers

None.

## Charter

None.

## Examination

None.
