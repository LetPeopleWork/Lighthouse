# Design F5: Lighthouse reads Kanban as Code cards from a folder

Story #6983. Decisions are in `../feature-delta.md` (D61 to D78), the choice of how to read is ADR-309. Status: accepted, 2027-01-01, after an independent review. The files are read as they are, without git.
**Paradigm:** object-oriented, as in the backend. **Contexts:** Tracker integration, and Organisation setup, which stores one more setting. Builds on `../f2-git-connector/design.md`.

## Shape

```
 Settings › System ›        Connection form        Refresh, workflow picker
 Connections                (GraphQL)              (unchanged)
      │ add, remove              │ list                 │
      ▼                          ▼                      ▼
 AllowedCardFolders (new) ◄──────┴──────────  KanbanAsCodeConnector
      │            │                       (changed: picks the reader)
      ▼            ▼                            │              │
 IAllowedFolders   ICardFolderReader (new port) ┘    ICardRepositoryReader
 (new, in          │                                 (https, unchanged)
 Organisation      ▼
 setup) →       CardFolderReader (new): the files on disk
 AppSettings
                   both give CardRepositoryFiles
                                │
                Card, WorkflowFile, CardFolder (the card handling, one and the same)
```

| Piece | Where | New or changed |
|---|---|---|
| `ICardFolderReader`: folder → the path and header of every Markdown file; and "can this folder be read?" | TI `Application`, because the service for the allowed folders uses it too | new driven port |
| `CardFolderReader` | TI `Adapters/Connectors/KanbanAsCode` | new, the only class that touches the disk |
| `AllowedCardFolders`: list, add, remove, and "is this folder allowed?" | TI `Application` | new application service |
| `IAllowedFolders`: reads and stores the list | OS `Contracts`, one row in `AppSettings` | new small contract. TI uses contracts of OS already. No migration |
| One query and two changes (add, remove) | TI `Adapters/GraphQl` | new, for System Admins; `schema.graphql` changes |
| `KanbanAsCodeConnector` | | picks the reader by the way in |
| `AuthenticationMethodSchema`, `AuthenticationMethodKeys`, `CardRepositoryOptionNames` | | one more way in, `kanbanascode.folder`, with one field `Folder`, marked as the address (`IsAddress`): without that, a save that leaves the fields out, such as a rename through the API, would remove it |
| `WorkflowFiles`, `WorkflowFile`, `CardSources` | TI `Domain/Cards` | the branch can be absent, which is something else than empty (the default branch). Then a branch named in `sources` is ignored instead of refused, because a folder has none, and the sentences say "in this folder". All other rules stay |
| `RepositoryFile`, `CardHeaderReader`, `CardRepositoryFiles`, `CardItem`, `RefreshFindingsReporter` | | reused as they are |
| The git reader, domain events, roles, metrics, forecasting | | unchanged |

TI is `Modules/TrackerIntegration`, OS is `Modules/OrganisationSetup`.

## Reading a folder

- Every `.md` file in the folder and below it, as with https. Only `.git` is skipped. Paths are written with `/` on every system and start at the chosen folder, so a unit names its workflow file as with https.
- A **link** is not followed. A linked folder is skipped, and a linked `.md` file is reported as a card that cannot be read, so its item stays.
- A file that cannot be opened, for example because another program holds it, is reported the same way. A half-written file usually has a broken header and ends there too.
- A file that is gone between the listing and the reading counts as not there.
- A **folder** below that cannot be listed ends the read, because its cards would look deleted. The message names that folder, with the sentence that fits the cause.
- No workflow file, or no cards in the folder it names, fails the refresh as today (DE7 of F2).
- **Nothing is written** and nothing is kept in memory between reads. Files are opened so that others can go on writing and deleting them.
- **Limits:** 60 seconds, 1 MB for each file, and 200 MB by the count of F2 for entries, paths and headers. The text of a file is dropped once its header is read. A drive that hangs cannot be interrupted, so the read is given up after 60 seconds.

The connection stores one full path. The form takes it apart into the allowed folder and the rest. So the list and the connections do not have to be kept in step: what counts is the check at every read.

## Allowed folders

- Each entry allows that folder and everything below it. Paths are compared after `..` is worked out, by whole parts, so `/repos-old` is not inside `/repos`. Upper and lower case are the same on Windows only.
- **Adding** checks: a full path, the folder exists and can be read. Spaces and the quotes of Windows' "Copy as path" are dropped. An entry that is there already is not added twice. Only the new entry is checked (D72).
- **Removing** asks nothing. A connection that uses it fails at its next refresh, and its last data stays.
- **Every read checks again** that the folder is allowed, and that no part of the path below the allowed entry, down to the chosen folder, is a link or a Windows junction. Otherwise a link in `/storage/repos` could lead to any other folder. The allowed entry itself may be one. What counts is whether the part has a target, not Windows' general mark for special files, which files of OneDrive have too.

**What the list is, and what it is not.** The same person, a System Admin, allows folders and creates connections, and with sign-in off that is everybody. So it keeps mistakes away, but it does not protect a server from its own admins. What they could reach is
little: only the headers of Markdown files beside a workflow file are shown. In Docker only mounted folders can be reached.

## What the user sees (sketches confirmed, D78)

Settings › System › Connections, below the list of connections. Shown while the tracker is offered (D33), or when the list has an entry:

```
 Folders Lighthouse may read
   Each entry allows the folder and everything below it.
   (/storage/repos  x)  (/storage/other/cards  x)
   [ Full path of a folder, for example /storage/repos ]
```

Connection form, with "Folder" chosen:

```
 Access             [ Folder                ▾]
 Allowed folder     [ /storage/repos        ▾]   Manage allowed folders
 Folder inside it   [ lighthouse-backlog     ]   (optional)
```

Reused: `ItemListManager` (chips and an input) for the list, `CouldNotLoad` and the spinner of the connection list, and the form's own text fields. New: one small component for the two fields, because the form builds one box for each field today.
It is used when the chosen way in has the field `Folder`, in both places that show these fields: `ConnectionAuthSection.tsx` (editing) and `CreateConnectionWizard.tsx`, which draws its own boxes. Taking a path apart and putting it together is a function with its own tests.

| State | Settings | Connection form |
|---|---|---|
| Loading | spinner in the place of the list | the dropdown is disabled and shows a spinner |
| Could not load | "Could not load the allowed folders." with Retry | the same |
| Empty | only the input | "No folder is allowed yet." and the link "Manage allowed folders" |
| The stored folder is no longer allowed | | the path is shown with "This folder is no longer allowed." |

| Situation | Message (confirmed, D77) |
|---|---|
| Not a full path | "Enter the full path of the folder, for example /storage/repos." |
| Not there | "There is no folder '/storage/repos'. If Lighthouse runs in Docker, enter the path inside the container." |
| No right to read | "Lighthouse has no right to read the folder '/storage/repos'." |
| The disk answers with an error | "The folder '/storage/repos' could not be read. Check that its drive is connected." |
| Not allowed | "Lighthouse may not read the folder '/x'. A System Admin can allow it under Settings › System › Connections." |
| A link on the way | "The folder '/storage/repos/x' is a link. Allow the folder it leads to instead." |
| No workflow file | "No workflow file found in this folder." |
| The unit names a file that is not there | "There is no file features/workflow.md in this folder." |
| Too slow, too large | "Reading the folder took too long / needs too much memory, so Lighthouse stopped. Choose the folder that holds only the cards." |

**Name of the tracker (D78):** "Kanban as Code (Folder or git)" instead of "Kanban as Code (git Repo)", because a folder needs no git.

## What must always hold

| # | Rule | Proof |
|---|---|---|
| F5-M1 | No file outside the allowed folders is read | `AllowedCardFoldersTest` and rows with links in `CardFolderReaderTest`, above and below the chosen folder |
| F5-M2 | The same files give the same cards from a folder as over https | one test reads one set of files both ways, with a branch named in `sources` |
| F5-M3 | What cannot be read never looks like a deleted card, except a file that is really not there | rows in `CardFolderReaderTest` |
| F5-M4 | Nothing in the folder changes | the reader test compares the folder before and after |
| F5-M5 | An edit without fields never removes the folder | a row beside the one for the other trackers' addresses |

**No formal model:** a read keeps no state. What a refresh keeps is modelled in F2 and does not change.

## Patterns weighed

| Pattern | Chosen? | Why |
|---|---|---|
| Two small ports with one result type | yes | https stays untouched, and both meet before the card handling |
| A JSON list in the `AppSettings` table | yes | a short list that nothing refers to; a table of its own would need a migration |
| Storing "allowed folder + rest" in the connection | no | two records to keep in step |
| A folder browser, a watcher on the folder, a memory between refreshes | no | not needed for a first version |

## Tests in the area

No class that starts a web host is in this area, and F5 adds none: the oracle runs at the service port with temporary folders. `AuthenticationMethodSchemaTest`, `CommittedGraphQlSchemaTest` and `TrackerIntegrationMembership` change, and for `IAllowedFolders` also `OrganisationSetupModuleBoundariesArchUnitTest`, `OrganisationSetupPublishesItsContractsArchUnitTest` and `ContextContractsMembership`.
Frontend: the rules go into `.test.ts` files, with one component test each for the list and for the two fields. `CreateConnectionWizard.test.tsx` (27 tests, 10 s) is not extended: that the wizard shows the two fields gets a small file of its own. Links need a right on Windows that CI may not give; there these rows are skipped with a message.

**Tests on top of the approved ones:** `CardFolderReaderLimitsTest` and `useAllowedCardFolders.test.tsx` were added for findings of the slice review. Our test rules win over nWave's rule against that: such a test is judged by whether it can fail and repeats nothing. Tests of the mutation round come the same way.

## Slice

One slice, size M. **F5-S1:** a System Admin allows a folder, picks it in a connection with a path inside it, chooses a workflow, and a unit shows its cards, also changes that are not committed. Every reason why a folder cannot be read is named.
Profile (D77): `thorough`, because it reads files of the server.

## Words for ADR-270 and `ARCHITECTURE.md`

*Card repository* stays for https. New: *Card folder on disk*, a folder whose cards a connection reads as files; *Allowed folder*, a folder a System Admin lets Lighthouse read, with everything below it. No new context and no new edge. `ARCHITECTURE.md` §4 names the folder.
