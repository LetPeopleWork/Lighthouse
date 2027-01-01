# Product brief: story\-6980\-kanban\-as\-code\-connector

## Request

```text
As a Lighthouse user who keeps work as cards in git, I connect the repository and see the same metrics and forecasts as with any other tracker. Works with any git URL, with an optional token. A unit on the lowest level shows its cards with cycle time, throughput, age and WIP. Units on higher levels show their items, linked through the parent. I see which cards could not be read, and why. For our own items, Lighthouse shows the same numbers from ADO and from the cards, or the difference is explained. Read-only.
```

## Work

L

```text
Someone who keeps work as cards in git gets the same flow metrics and forecasts as with any other tracker
```

### Rework

None.

## Promises

### P1

Outcome

```text
A System Admin connects a git repository by its https address, with an optional branch and an optional access token, and the connection check says in plain words why a repository cannot be used
```

#### Amendment

None.

### P2

Outcome

```text
A unit on the lowest level that picks a workflow file gets its states from it and shows the cards with cycle time, throughput, age and WIP
```

#### Amendment

None.

### P3

Outcome

```text
A refresh never removes a stored item unless a complete and valid read of the repository shows that its card is gone, or that its card is in a state the unit does not list
```

#### Amendment

```text
The maintainer, 2026-12-31
```

```text
yes, removed from unit, like other trackers
```

### P4

Outcome

```text
The tracker is only offered when the server setting Preview__KanbanAsCode is on; connections that exist keep working when it is switched off again
```

#### Amendment

None.

### P5

Outcome

```text
The access token is sent only to the host the user named, never without encryption, and never appears in a log or a message
```

#### Amendment

None.

### P6

Outcome

```text
A unit on a level above shows its cards linked to the cards below through their parent, with forecasts
```

#### Amendment

None.

### P7

Outcome

```text
The user sees which cards could not be read, and why
```

#### Amendment

None.

### P8

Outcome

```text
For the same items Lighthouse shows the same numbers from Azure DevOps and from the cards, or the difference is explained
```

#### Amendment

None.

### P9

Outcome

```text
Only the cards of a repository are downloaded, so a repository that also holds code, pictures or a long history is read quickly; units that read the same repository within a few minutes share one download, and a newer commit is always noticed
```

#### Amendment

```text
The maintainer, 2027-01-01
```

```text
I wonder whether we should cache it for 5-15 min, if we have several units that need the same git repo. [...] of course it shoudl be checked if something is newer
```

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
With the preview setting on, a System Admin connects a git repository, picks a workflow file for a unit on the lowest level, and the unit shows its cards with cycle time, throughput, age and WIP; a failed or incomplete read removes nothing
```

#### Promises

P1

P2

P3

P4

P5

#### Depends on

None.

#### Slice work

None.

### S2

```text
A unit on the level above shows the Epics linked to their Features, with forecasts
```

#### Promises

P6

#### Depends on

None.

#### Slice work

None.

### S3

```text
The refresh history names each card that could not be read and why
```

#### Promises

P7

#### Depends on

None.

#### Slice work

None.

### S4

```text
The numbers of one unit read from Azure DevOps and from the cards are the same, or each difference is explained
```

#### Promises

P8

#### Depends on

None.

#### Slice work

None.

### S5

```text
Choosing a workflow file and refreshing a unit of a large repository download the file list and the Markdown files only, and show the same cards as before
```

#### Promises

P9

#### Depends on

None.

#### Slice work

None.
