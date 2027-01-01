# Acceptance brief: story\-6983\-cards\-in\-a\-folder

## Slices

None.

## Expectations

### Rows

#### E1

##### Promises

P1

```text
With the tracker offered, I create a connection to 'Kanban as Code (Folder or git)' by giving a folder instead of a URL. I am asked for no token and no branch to use it, it saves, and when I edit it later it still shows the same folder and path.
```

```text
Does not show that existing connections over https keep their URL, token and branch behaviour, nor that the wording of the form is clear to a first-time user. The preview setting that offers the tracker is a maintainer decision, not part of the promise.
```

None.

None.

None.

#### E2

##### Promises

P2

```text
A unit's items and the workflow picker follow the files as they are in the folder now: after I edit, add or delete a card file without committing, the next refresh shows the change, and a folder with no git at all shows its cards the same way.
```

```text
Does not see very large folders, files being written while a refresh reads them (items that vanish and come back at the next refresh are accepted), or how a network drive behaves. There is no display of how old the data is.
```

None.

None.

None.

#### E3

##### Promises

P2

```text
The same cards read from a folder and over https give the unit the same items, states, dates and numbers, and unreadable or hidden files and repeated card numbers are reported or left out the same way.
```

```text
Only the card set used in the comparison is seen. Dates that over https come from git history are compared only for cases in that set, in particular for a folder without git.
```

None.

None.

None.

#### E4

##### Promises

P3

```text
As System Admin I add and remove allowed folders under Settings, System, Connections; others cannot change the list. A connection picks one allowed folder, or a folder below it through the optional path inside, and shows the cards found there; a new entry that cannot be used is refused with the reason.
```

```text
Only a new entry is checked, and removing asks nothing (maintainer decisions), so neither a later-broken entry in the list nor an accidental removal is seen here. There is no folder browser. That others cannot change the list is read from 'A System Admin allows folders'.
```

None.

None.

None.

#### E5

##### Promises

P4

```text
When I enter a folder or path that is missing, not readable, a link, or not allowed, I am told which of these is the problem and it is not accepted as a working connection.
```

```text
Shows one Linux case per reason; does not see other causes such as a stalled network drive, Windows junctions or permissions, or a folder that changes between the check and the save.
```

None.

None.

None.

#### E6

##### Promises

P4

```text
When a folder that worked becomes missing, unreadable, a link or no longer allowed, the next refresh fails and names that reason, and the unit's items and numbers stay as they were after the last good refresh.
```

```text
Does not see a folder that is only partly changed or partly readable beyond the cases run, nor long outages; nothing tells the user how old the kept data is.
```

None.

None.

None.

#### E7

##### Promises

P5

```text
A link or a path with '..' that leads out of the allowed folders brings no card or content from outside into Lighthouse, and after connecting and refreshing, the folder holds the same files with the same content as before.
```

```text
Sees only what appears on screen and what differs in the folder compared; it cannot prove that no file outside was ever opened or nothing else was ever written. Architectural absence goes to candidate review.
```

None.

None.

None.

#### E8

##### Promises

P6

```text
On a Linux server, I get from allowing a folder to seeing its cards on a unit using only the app, with no setting, variable or file changed outside it.
```

```text
Standalone, Docker with a mounted folder, Windows, macOS and network drives cannot be shown by this examination, so 'works the same' there is not verified by this row.
```

None.

None.

None.

### Waivers

None.

## Charter

None.

## Examination

None.
