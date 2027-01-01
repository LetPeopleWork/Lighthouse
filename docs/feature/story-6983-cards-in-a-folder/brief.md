# Product brief: story\-6983\-cards\-in\-a\-folder

## Request

```text
Story 6983: Lighthouse reads Kanban as Code cards from a folder on the machine it runs on, as plain files without git. A System Admin sets in the app which folders may be read. A connection picks one of them and, if needed, a path inside it.
```

## Work

M

```text
Metrics and forecasts for cards on a disk Lighthouse can reach, without a download and without git
```

### Rework

None.

## Promises

### P1

Outcome

```text
A connection to the tracker 'Kanban as Code (Folder or git)' accepts a folder instead of a URL, without a token and without a branch.
```

#### Amendment

None.

### P2

Outcome

```text
A unit shows the cards as the files in the folder are now, also when they are not committed or when the folder has no git at all, with the same card handling as over https.
```

#### Amendment

None.

### P3

Outcome

```text
A System Admin allows folders under Settings, System, Connections, each with everything below it, and a connection picks one of them with an optional path inside it.
```

#### Amendment

None.

### P4

Outcome

```text
A folder that is missing, not readable, a link, or not allowed is named as the problem, both when it is entered and at a refresh, and the last good data stays.
```

#### Amendment

None.

### P5

Outcome

```text
Nothing outside the allowed folders is read, and nothing in a folder is changed.
```

#### Amendment

None.

### P6

Outcome

```text
It works the same in Standalone, in Docker with a mounted folder, and on a server, with no setting outside the app.
```

#### Amendment

None.

## Scope

None.

## Decisions

None.

## Journey

None.

## Slices

### S1

```text
A System Admin allows a folder, picks it in a connection with a path inside it and chooses a workflow file, and a unit then shows the cards of that folder, also changes that are not committed. Every reason why a folder cannot be read is named.
```

#### Promises

P1

P2

P3

P4

P5

P6

#### Depends on

None.

#### Slice work

M

```text
Cards on a disk Lighthouse can reach give metrics and forecasts
```

##### Rework

None.
