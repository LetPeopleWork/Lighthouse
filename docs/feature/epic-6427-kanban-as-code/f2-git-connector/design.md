# Design F2: Lighthouse reads Kanban as Code cards from git

Story #6980. Decisions are in `../feature-delta.md`, the git choice is ADR-303. Status: proposed, 2026-12-24; checked against the code
and corrected on 2026-12-31, after Story #6967 moved the connections to GraphQL.
**Paradigm:** object-oriented, as in the backend. **Contexts:** Tracker integration, plus one finding kind in Work Items.

## Shape

```
 Connection page         Unit set-up (board picker)     Refresh
 (GraphQL and REST)      (GraphQL and REST)             (update queue)
       │                        │                            │
       ▼                        ▼                            ▼
 ConnectionChanges,       ConnectionBoards             LeafItemDownload
 ConnectionCheck                │                            │
       ▼                        ▼                            ▼
 IWorkTrackingConnector   IBoardInformationProvider   IUnreadableItemSource (new)
       └────────────────────────┼────────────────────────────┘
                                ▼
                    KanbanAsCodeConnector  (new)
                       │                │
           ICardRepositoryReader     Card, CardMove, WorkflowFile
           (new; LibGit2Sharp over   (new, pure)
            .NET's HTTP client)      parse → check → moves
                       │
                  any git host
```

TI is `Modules/TrackerIntegration`, OS is `Modules/OrganisationSetup`, both in `Lighthouse.Backend`.

| Piece | Where | New or changed |
|---|---|---|
| `KanbanAsCodeConnector` | TI `Adapters/Connectors/KanbanAsCode` | new |
| `ICardRepositoryReader`: address, branch, token → the text files of the newest commit | the same folder | new driven port, so tests need no network |
| `GitCardRepositoryReader` and `GitOverHttp` | the same folder | new, see "Reading the repository" |
| `CardHeaderReader` (YAML) | the same folder | new. YamlDotNet may not be used in `Domain`, which knows only the kernel and .NET |
| `Card`, `CardMove`, `CardState`, `WorkflowFile`, `CardFolder` | TI `Domain/Cards` | new, pure. `CardFolder` holds all cards of one read and says which stored items stay |
| `IUnreadableItemSource` | TI `Contracts` | new small capability (DE3) |
| `IOfferedTrackers`: which trackers this server offers | TI `Contracts` | new; the one place that knows `Preview__KanbanAsCode` |
| `WorkTrackingSystems.KanbanAsCode` | `Models` | new, added at the end because the number is stored |
| Database, domain events, roles, forecasting, metrics | | unchanged, no migration |

**Backend lists of trackers.** One entry each: `Tracker` with its two switches (GraphQL, new since #6967), `LevelReach`,
`WorkTrackingConnectorFactory`, `WorkTrackingSystemFactory`, `AuthenticationMethodKeys`, `AuthenticationMethodSchema`,
`TrackerIntegrationModule`, `DataRetrievalSchemaDto`, `ProposedItemTypes` (none), `ConnectionMapping.UsesItemTypes`.

- **No entry needed any more:** `SupportedConnectionDefaults` answers "none" by itself, and `WizardsController` asks
  `ConnectionBoards`, which asks the connector whether it has boards.
- **`LevelReach`:** the lowest level only in F2-S1, every level from F2-S2. Until then the connector cannot read a level
  above, and offering one would fail at the first refresh.
- **The committed contracts change too:** `Lighthouse.Frontend/schema.graphql` and `Lighthouse.Backend/openapi/v1.json`.

**Frontend lists of trackers.** One entry each: `WorkTrackingSystemConnection.ts`, `nameOfTracker.ts`,
`connectionFromAnswer.ts` (two maps, new since #6967), `DataRetrievalSchemaDefaults.ts`, `DataRetrievalWizardRegistry.ts`,
`connectionFormRules.ts` (`TRACKERS_WITHOUT_ITEM_TYPES`, moved there), `AdditionalFieldsEditor.tsx`.

| Changed for this tracker | How |
|---|---|
| The picker's noun, today "Board" or "Team", decided in `CreateWizardShell.tsx` and again in `GeneralSettingsComponent.tsx` | comes from the wizard entry, so "Workflow" fits |
| The sign-in choices of a stored connection, today looked up in the list of trackers | come with the connection, see "Hidden until the standard is settled" |
| `ConnectionMappingPanel.tsx` prints the tracker's code name | uses `nameOfTracker` |
| "Access" as the word for the sign-in choice, as in the sketch | said by the tracker; the others keep "Authentication" |
| `usageDataReporter.ts` and `EditConnection.tsx` | the map must name every tracker, so this one says "nothing": connecting it sends no event (D33) |
| Refresh findings: kind, log sentence, `refreshFindingSentences.ts` | F2-S3. One new kind; it concerns no setting, so the setting becomes optional |

## Reading the repository

One read does everything over one conversation with the host. LibGit2Sharp keeps the git part: what to ask for, and unpacking
the answer. **Every byte goes through .NET's own HTTP client.** The library has a documented place for this
(`RpcSmartSubtransport`, registered under a scheme of our own, so nothing else in the process changes). `GitOverHttp` is that piece.

The other way was a first request of our own, then the library's own network code on a thread that is left behind when a server goes silent.
The third trial of ADR-303, on 2026-12-31, on Linux with LibGit2Sharp 0.32.0, showed that the thread is not needed:

| Case | Library's own network code | Through .NET's HTTP client |
|---|---|---|
| Open repository, right token, our public repository on GitHub | read | read |
| Server silent from the start | cannot be stopped | stops at the limit |
| Server goes silent in the middle of the download | cannot be stopped | stops at the limit |
| Redirect | followed; asks for the token again at the new host | not followed, nothing is sent there |
| Wrong token, no token | the library asks twice | one answer, 401 |
| More than the size limit | stops | stops |
| SHA-256 repository | "unknown object format" | the same |
| Six reads side by side | not tried | read |

So there is no first request, no thread to leave behind, no limit on such threads, and nothing that lives on after a read. This also uses the
machine's certificates and proxy settings the way the rest of Lighthouse does. The piece is about 80 lines.
**Not tried:** Windows, macOS, the single-file Standalone build, and a real token on GitHub, GitLab, Bitbucket and Azure DevOps.
If it fails there, the way back is the one in ADR-303.

**What each answer means**

| Answer | Result |
|---|---|
| 200 and git's own content type | go on |
| 401, 403, 404 | "The repository was not found, or the token has no access to it." |
| Redirect to another address that ends like the one asked for (`/info/refs`) | refused, and the message names the address to enter: scheme, host and path only. A user name, a query and a fragment are cut off, because the host chose that text and it could hold a secret. An address that is not `https` is not named; the answer is then the one for 401. GitLab redirects like this when `.git` is missing. |
| Any other redirect | the same as 401. Azure DevOps sends a caller without a token to its sign-in page. |
| 200 with something else | "This address is not a git repository." |
| No answer, or not finished after 60 seconds; more than 200 MB | refused, and the message names the limit |
| The library reports the format `sha256` | the SHA-256 message. It goes away by itself when the library can read it. |
| No commit, or the branch is missing | refused, and the message names the branch |

**The token (P5).** It is put on requests to the configured address and on no other. Redirects are never followed, so there is no second host.
With a token only `https` is accepted; this is checked before the first request. Messages are ours: they carry the
host and never the token, a header or the library's own text. An address with a user name or password in it is refused.

A read takes place in a new temporary folder without a checkout. The folder is deleted whatever happens. A cancelled refresh stops the read.

## What the user sets up

- **Connection:** how the repository is reached (D30), with the fields that belong to it. This is the sign-in choice every
  tracker already has, so a new way in is one more entry and no new form:

  | Choice | Fields | When |
  |---|---|---|
  | HTTPS, no sign-in | address, branch, local copy | this Story |
  | HTTPS with access token | the same, and the token | this Story |
  | Folder on this computer | folder, branch | Story #6983, not for Standalone only (D48); which folders a server may read is settled there |
  | SSH | | not planned (D29) |

  HTTPS is there twice, because Lighthouse asks for every secret of a method again when the address changes, and an empty optional token would block that.
  The address is marked as the address (`IsAddress`), so the token never goes to a new one unasked.
- **Unit:** it reads one workflow file. The path of that file, from the root of the repository, is the unit's query value.
  There are two ways to set it:

  | Way | Path | States |
  |---|---|---|
  | By hand | typed into the unit's query field | entered by hand, as with a typed query on any other tracker |
  | With the picker | chosen from the workflow files that exist | filled in from the file |

  The data retrieval schema of this tracker is a **free text field labelled "Workflow file"**, with `features/workflow.md` as its placeholder.
  It is required, and both ways write the same value. Spaces around the path and a `/` at its start are dropped; upper and lower case count.

  A typed path is checked when the unit is validated, and again at every refresh. The answer is always a plain message, never "no cards":

  | The path | Answer |
  |---|---|
  | names no file | "There is no file features/workflow.md on the default branch of this repository." With a named branch, the message names it. |
  | names a file that is not a workflow file | "README.md is not a workflow file. A workflow file is called workflow.md, and its header has `key` and `states`." |
  | names a workflow file with a mistake | the message of the sketch: "features/workflow.md cannot be used: ..." |

  **All cards of the file count.** Item types are not used, as for Linear: since Epic #6474 a tracker either
  uses types, and then needs at least one, or has none (`ConnectionMapping`). A card's type is still shown.
- **Branch (optional):** empty means the default branch. Only this branch is fetched.
- **Keep a local copy (optional, off):** see "Large repositories". It arrives with F2-S5; the form does not show it before.
- **Retired states** are offered like the others, because old moves name them.

**Which files are workflow files:** every file called `workflow.md` whose header has `key` and `states`. The standard does
not say this yet (assumption A10). The rule is the same for a picked and a typed path. Two files with the same `key` are both refused and named.

A `sources` entry may name folders of this repository, with no branch or the connection's own. Anything else is refused with
a clear message.

## Hidden until the standard is settled (D33)

`Preview__KanbanAsCode` is a server setting, off unless it is set; a local development run (`IsDevEnvironment`) has it on.
It is not an Optional Feature, because those are listed in Settings and readable by every signed-in user.

- **Off:** neither list of trackers names it (`trackers` in GraphQL, `supported` in REST), and creating such a connection is
  refused in `ConnectionChanges.Create`, the one place both ways go through. `IOfferedTrackers` answers these questions.
  Today no such setting exists in the code; this is the first.
- **Checking with the setting off:** a stored connection is checked as always. A connection that is not stored yet gets
  "Kanban as Code is not available on this server.", the same sentence as creating one, and no request leaves the server.
- **Existing connections keep working** when it is switched off again: they refresh, can be checked and edited, and a unit can still choose them.

  | Screen | Where it gets its facts | With the setting off |
  |---|---|---|
  | Edit a connection | today the sign-in choices come from the list of trackers, so a hidden tracker would lose its fields. **Changed:** they come with the connection, as `signIn.methods` of the stored connection in GraphQL | all fields are there |
  | Choose a connection for a unit | the stored connections and their own `highestPlace` | nothing changes |
  | "No connection can fill this level. Add a ... connection" | the list of trackers | the hidden tracker is not proposed, which is right |

  `EditConnection.hiddenTracker.test.tsx` proves the first row: the list of trackers does not name the tracker, the page of a stored connection shows
  Access, address, branch and token, and saving sends the change.
  A mark "not offered" in the list of trackers was the other way. It would name the hidden tracker to every signed-in user, and each reader of the list would have to filter.
- **Why not on in `dev-latest`:** a release tags the already built image as `latest`, so both can be the same image. Our
  own instances pass `-e Preview__KanbanAsCode=true`.

This is part of F2-S1. It hides the tracker from users; the code and these documents stay public.

## From card to work item

| Lighthouse | Card |
|---|---|
| Reference id, name, tags, order | `id`, `title`, `labels`, `order` |
| Type | `type`, or `Card` if there is none |
| State | the `name` of the state, or its `id`. The unit's own lists say what counts as to do, doing and done, as for every tracker; the workflow file only fills them in at set-up. |
| History | `transitions`, always complete |
| Created | first transition |
| Started, Closed | the rule every tracker uses, `WorkItemCategoryCrossing`: the **last** time the card came into a doing (or done) state of the unit from outside. Coming back from done does not start it again. |
| Parent | `parent`, looked up in every workflow file of the repository |
| Dependencies | `dependencies` |
| Link | `url`, only `http` and `https` |

**The last start counts (D45).** The standard counts from the first start. The two differ only for a card that went back to a to-do state
and was started again. With a rule of its own this tracker would show other numbers than Azure DevOps for the same item (P8). Closed is the same in both (assumption A7).

`sle`, `wip` and `blocked` are not used in this Epic. SLE is the most useful one to add next.

## Decisions

| # | Decision | Why |
|---|---|---|
| DE1 | Reuse the board picker; a workflow file is a "board". | It already fills in states and categories. |
| DE2 | An unreadable card is reported and keeps what Lighthouse stored for it. While the ID of any card is in doubt, a refresh removes nothing; see "When an ID is known". | Lighthouse deletes stored items that a refresh does not name. One typing error would otherwise delete the item, its history and its place in a Delivery. |
| DE7 | A workflow file that is invalid or no longer there, a missing cards folder or a folder without cards fails the refresh. | Each would look like "everything was removed". Git cannot store an empty folder, so a folder without cards is a missing one. |
| DE3 | One read gives one answer: the items, what could not be read with the reason, and which stored items stay. The refresh hands in the stored IDs, so the rule about IDs stays in one place, `CardFolder`. It is a small optional capability of a connector, `IUnreadableItemSource`, and `LeafItemDownload` uses it; the others stay as they are. | Asking a second time would fetch again and could see a newer commit. |
| DE9 | All network traffic goes through .NET's HTTP client. | See "Reading the repository". |
| DE4 | A state the unit does not list does not exist for it, without a warning. A stored item whose card moves there is removed. This includes a renamed state, until the unit's lists are changed. | The same rule as for every tracker (D46). The cards carry their full history, so the dates come back with them. |
| DE5 | Every refresh reads all cards. | Reading them is quick. What takes time is the download, which the local copy solves. |
| DE8 | The features and their parents of one refresh are read from the same commit. | Otherwise a parent could be missing for one refresh. |
| DE6 | A wrong token and a missing repository get one message. | The host gives the same answer for both. |

### When an ID is known

A header can hold a wrong ID: a typing error, or a file that was copied. A file name can be wrong too; for the standard that is only a warning.
So an ID counts as **known** only when all of this is true:

1. The header can be read and has an ID that begins with the `key` of the workflow and a hyphen. A file name alone never gives an ID.
2. The file name does not name another stored item. It names an item when it is that ID, or begins with it and a hyphen; the longest
   such ID counts, among the stored ones and the one in the header.
3. If two files have the same ID, the file name also has to begin with it.

| Header | File | Stored | Result |
|---|---|---|---|
| `LH1-12` | `LH1-12-login.md` | LH1-12 | known |
| `LH1-12` | `login.md` | LH1-12 | known, nothing speaks against it |
| `LH-12`, or unreadable | `LH1-12-login.md` | LH1-12 | in doubt |
| `LH1-7` | `LH1-12-login.md` | LH1-7, LH1-12 | in doubt; LH1-12 would have been removed |
| `LH1-7`, in two files | `login.md` | LH1-7, LH1-12 | in doubt |

With one card in doubt, everything stored stays, also items whose cards are gone or in an unlisted state. They go at the first refresh after the
card is corrected. This also holds for a readable card. The log names the file in doubt.

**What is left:** a card gets another valid ID that no other file has, and its file name does not show the old one. That looks exactly like an
old card that was deleted and a new one. The old item is removed.

## Safety

Only System Admins create connections, as today. The rules for addresses are in ADR-303. Files are read from the commit and
never from disk, so a path or link inside the repository cannot reach the server's own files. One card may have at most
1 MB, and its header at most 10,000 values with every YAML alias counted as often as it is used. The token never appears in a log or message.

## Sketches (confirmed by the maintainer, 2026-12-31)

The checkbox "Keep a local copy" was taken out on the same day: every connection keeps a copy (D47). The rest of this document still describes the
copy as an option; the design revision at the start of F2-S5 changes that, together with ADR-303.

Connection, same form as the other trackers:

```
 Work tracking system   [ Kanban as Code (git Repo) ▾]
 Name                   [ Lighthouse backlog       ]
 Access                 [ HTTPS with access token ▾]
 Repository URL         [ https://github.com/…     ]
 Branch (optional)      [ default branch           ]
 Access token           [ ••••••••                 ]
                                   [ Validate ] [ Save ]
```

Unit set-up, the existing picker with its own noun:

```
 Select Workflow
 Workflow  [ features/workflow.md (LH1)            ▾]
   To do   Backlog, Next
   Doing   Implementation, Verification
   Done    Done
                                  [ Cancel ] [ Confirm ]
```

| Moment | What is shown |
|---|---|
| Loading | the picker's existing spinner |
| No workflow file | "No workflow file found in this repository." |
| No folder with cards | "No cards were found in 'features/cards', the folder named in features/workflow.md." |
| Token with an `http` address | "An access token is only sent over https. Enter an address that starts with https://." |
| Cannot be read | "The repository was not found, or the token has no access to it." |
| Repository in the SHA-256 format | "This repository uses git's SHA-256 format, which Lighthouse cannot read yet. Use a repository in the SHA-1 format." |
| Invalid workflow file | "features/workflow.md cannot be used: state 'next' has no category." |
| Refresh fails | the last good data stays; the refresh history shows the failure, as today |
| Unreadable cards | in the refresh history: "2 cards could not be read: LH1-12 (status differs from its last move), LH1-40 (no title)." |

## What must always hold

| # | Law | Checked by |
|---|---|---|
| M1 | A stored item is removed only after a complete, valid read in which every ID is known, and only when its card is gone or in a state the unit does not list | the model `models/keptItems.qnt`, `WhatARefreshKeepsTest` (property), and tests at the refresh: failing reader, unreadable card, wrong ID, missing or empty folder, broken workflow file. F2-S2: `WhatALevelAboveKeepsTest` |
| M2 | Readable cards plus reported cards are all `.md` files in the folders | property test `CardFolderTest` |
| M3 | Started and Closed follow only from the moves and the unit's lists, by the shared rule | property test `CardDatesTest`; the shared rule has its own tests |
| M4 | A card the checker accepts is readable here, and one it calls an error is not | one shared set of example files, used by both, in `CheckerExampleFilesTest` |

M1 holds in code because `LeafItemSync` removes what is not in `LeafItemDownload.RemoteFetch.StillOnTheTracker`. Today that set holds only what
was downloaded. For this tracker it is what `CardFolder` says stays. A failure throws, so the sync never runs.

The model says which items one refresh may remove, also when a header or a file name holds a wrong ID. Its three rules hold up to 4 steps, and each of six
wrong versions fails; the run is in `models/keptItems.results.txt`. No model is needed for the network: a read shares nothing with another read
and leaves nothing behind.

**The example files (M4).** The rules exist twice, in Python and in C#. Proposal for `kanban-as-code`:

```
examples/checked/
  valid/<case>/…          workflow.md and cards/, no error
  invalid/<case>/…        the same, and expected.txt: the files the checker must call an error
```

`tools/smoke-test.py` runs the checker over both, so the files prove themselves there. Nothing in them names a product (D44). Lighthouse keeps
a copy at `Lighthouse.Backend.Tests/TestData/kanban-as-code/`, with the commit it came from in a file next to it. A change there reaches
Lighthouse when somebody copies it again. Until the folder exists there, S1 starts it here and it is offered to `kanban-as-code` afterwards.

## Patterns weighed

| Pattern | Decision |
|---|---|
| Ports and adapters | Yes, as for every tracker |
| Small capability interfaces | Yes, for unreadable cards (DE3) |
| Value objects for card, state and move | Yes, they make an invalid card impossible to pass on |
| Local copy | Only as an option of the connection (D27) |
| Domain events | None new; a refresh raises the same ones |
| Our own first request, then a thread that may be left behind | No. A silent server would hold a thread for as long as the process runs, and a limit on such threads would then lock the repository out |

## Slices

| Slice | Change against DISCUSS |
|---|---|
| F2-S1 lowest level | the trial of the git library came first and passed on Linux (D42); Windows, macOS and the single-file build follow in CI. M1 is part of this slice. |
| F2-S2 levels above | none |
| F2-S3 unreadable cards | only shows them; keeping their data is already in S1 |
| F2-S4 comparison with ADO | needs F1 |
| F2-S5 local copy | new (D27); for every connection, and built right after F2-S1 (D47) |

### Steps inside F2-S1

F2-S1 is too large for one crafter and one reviewer at once: about 60 files, two new packages, and rules of three kinds (network, cards, refresh).
It stays one slice with one oracle, and is built in three dispatches. Every step is committed on its own and builds, on both stacks.

**The oracle comes before dispatch A.** It compiles against the code of today: a real throwaway git repository behind a small server on the same
machine, and the tracker named by its text, not by a type that does not exist yet. The same holds for `AConnectionToACardRepositoryTest`, `AHiddenTrackerTest` and the two frontend tests.
They are committed red, locally, and turn green by step 6. **Nothing is pushed before that**, so CI never sees them red. The tests that name new
types are written at the start of their step and are green at its end: `CheckerExampleFilesTest`, `CardFolderTest` and `CardDatesTest` in step 2, `GitCardRepositoryReaderTest` in step 3,
`WhatARefreshKeepsTest` in step 5. The token over `https` is tested at the reader, where the test can trust its own certificate.

Three more cases are proven in their step, not in the oracle. Step 4: `OfferedTrackersTest` says that a development run offers the tracker and any
other server only with the setting. Step 5: a unit with a typed path is refused when it is validated, once for a path that does not exist and once for a
file that is not a workflow file, such as `README.md`, each with its plain message.

**One rule about the code changes with step 2.** `TrackerIntegrationDomainLayoutArchUnitTest` lists every type of the module's domain, four today.
The card types join that list by name, and the test is renamed so that it no longer says "four". What the domain may reach stays as strict as it is.

In every step, "green" means everything except those red tests.

| Dispatch | Step | Result |
|---|---|---|
| A | 1. Prefactoring: the picker's noun comes from the wizard entry; both lists of trackers ask `IOfferedTrackers`; `TrackerNames` moves out of `Tracker.cs` into a file of its own; the rule for additional fields moves to `connectionFormRules.ts` | nothing changes for a user |
| A | 2. Cards and workflow files, pure, with the example files (M2, M4) | not connected yet |
| A | 3. The reader with its limits, answers and the token rule (P5), and the two packages | not connected yet |
| B | 4. The tracker, hidden: every backend list, the setting (P4), check, create, and the picker's answers (P1). The sign-in choices come with the stored connection. The frontend files that must name every tracker, or the build fails: `WorkTrackingSystemConnection.ts`, both maps in `connectionFromAnswer.ts`, both in `DataRetrievalSchemaDefaults.ts`, `usageDataReporter.ts` and with it `EditConnection.tsx` | works over GraphQL and REST when the setting is on; `pnpm build` is clean |
| B | 5. The refresh: `IUnreadableItemSource`, M1 and M3 (P2, P3) | a unit shows its cards |
| C | 6. The other frontend lists, the form and the picker; ADR-270 and `ARCHITECTURE.md` | complete |

The reviewer judges each dispatch. CI shows Windows, macOS and the single-file build after step 6; if the reader fails there, the way back is the one in ADR-303.

**Several types in one file.** Of the backend files that step 1 to 6 touch, only `Tracker.cs` holds two types that are not variants of one: the enum and its
mapping. It is split first. `ConnectionChangeOutcome.cs` and `LevelReach.cs` hold variants, and `LeafItemDownload.cs` a record nested in its class. They stay.

## Tests in the area

Timings: backend CI run 52761667074 (2026-12-30), frontend CI run 52974622750 (2026-12-31).

**Backend, classes that start a host.** F2-S1 adds to none of them; its tests run at the service port (`ServicePortHarness`).

| Class | Tests | Time | Plan |
|---|---|---|---|
| `ServiceNowTeamSyncAcceptanceTest` | 5 | 1.0 s | reads a lowest-level unit through a refresh. Its rows move to the service port in step 5, if they need nothing but the refresh |
| `ConnectionFieldChange.Slice02ConnectionsSayWhoUsesThemTest` | 4 | 2.0 s | another subject (who uses a connection), stays |
| the `ConfigureOncePerConnection` classes | | 0.3 to 10.4 s each | inherited defaults, belongs to #6966 |

**Backend, tests that count every tracker** and change with the new value: `WorkTrackingSystemConnectionsControllerTest` (it compares with the
length of the enum, which is wrong for a hidden tracker), `DataRetrievalSchemaDtoTest`, `HighestFillablePlaceDtoTest`,
`WorkTrackingSystemConnectionDtoTest`, `SupportedConnectionDefaultsTest`, `AuthenticationMethodSchemaTest`,
`CreatingCheckingAndEditingConnectionsOverGraphQlTest`, `CommittedGraphQlSchemaTest`. The tests of the edit page take the sign-in choices from the connection. The list `TrackerIntegrationMembership` names every new type.

**Frontend, the slowest component tests**

| File | Tests | Time | Plan |
|---|---|---|---|
| `ModifyTeamSettings.test.tsx` | 36 | 14.3 s | not touched |
| `CreateConnectionWizard.test.tsx` | 27 | 10.0 s | not extended; the rules of the form are in `connectionFormRules.test.ts` |
| `AdditionalFieldsEditor.test.tsx` | 43 | 5.1 s | step 1: "this tracker has additional fields" becomes a function, and its rows move to a `.test.ts` |
| `BoardWizard.test.tsx` | 40 | 3.6 s | step 1: the rows about the noun move to `DataRetrievalWizardRegistry.test.ts`, one stays |
| `GeneralSettingsComponent.test.tsx` | 41 | 3.0 s | step 1: the same |
| `CreateWizard.boardPicker.test.tsx` | 10 | 1.8 s | step 1: the same |

## Words for ADR-270 and `ARCHITECTURE.md`

F2-S1 adds these to the glossary of Tracker integration:

| Term | Meaning |
|---|---|
| Card | One item kept as a markdown file. It becomes a Work Item or a Feature. |
| Workflow file | The file that names the states and where the cards are. A unit reads the cards of one. |
| Move | One entry in a card's history: the state it came into, and when. |
| Card repository | The git repository, at one branch, that a connection reads. |
| Unreadable card | A card the rules refuse. It keeps its stored item and is never read as "gone". |
| Known ID | The ID in a card's header, when nothing speaks against it. While one card has none, a refresh removes nothing. |
| Offered tracker | A tracker this server lets somebody connect. A tracker that is not offered still works where it is connected. |

It also changes: the capability row (`IUnreadableItemSource`), the level-reach row, "address of a connection", the context map's row for trackers
(git hosts are a new external side), and row 1 of the module table in `ARCHITECTURE.md` §4 (six connectors).

## Large repositories (D27)

A repository that holds only cards stays small. Cards next to code do not: Lighthouse's own repository is 269 MB, and the
git library fetches the whole history of a branch.

1. **Name the branch.** With the cards on a `kanban` branch of their own, as the standard suggests, only that branch is
   fetched, however large the code is. This is part of F2-S1.
2. **Keep a local copy** (F2-S5). Lighthouse keeps the fetched repository in its data folder and later fetches only what is
   new. The copy is only a cache: if it is missing or damaged it is fetched again, each instance has its own, and it goes
   away with the connection or when the option is switched off. It holds the customer's files unencrypted, which the help
   text says.

Without a copy a fetch stops at 60 seconds or 200 MB. The message names both ways out; before F2-S5 it names the first only. With a copy the first fetch may
take 10 minutes and 5 GB. Only one refresh at a time uses a copy, a changed address or branch discards it, and the token is
never written into it.

## Later: writing back (own Epic, D5)

Nothing in this design stands in the way. What it would look like:

- The port exists: `IWriteBackTarget` gets all updates of a round at once. That fits git, because one round becomes **one
  commit** and one push, not one per card.
- Lighthouse changes only its own lines in a card, under one field such as `forecast`, and leaves every other byte alone.
  It uses the same line rules as the `card` command (F3). It writes only values that changed and no "updated at", so a
  quiet day makes no commit.
- The commit is built from the fetched repository without a checkout, then pushed. If the push is refused because someone
  was faster, Lighthouse fetches again and repeats it, at most three times.
- It needs a token that may write, and a branch that accepts direct pushes. Validation checks both.
- To decide then: the field names (F-2 and F-3 of the standard), whether forecasts in the card are too noisy and belong in
  a file of their own, and who the commit's author is.

## Later: a repository on the same machine

| Case | Today's design |
|---|---|
| A git server in the company network | works, it is a normal `https` address |
| A folder Lighthouse can reach (D48) | its own Story #6983, after this one: the reader takes a path instead of an address |
| A folder on the machine of a shared server | refused. Anyone who may create connections could otherwise read files of the server. An operator could allow one folder in the configuration. |
| A folder without git | the standard allows it; it would be another small reader behind the same port |

A local repository is read at its last **commit**, not with unsaved work, so that it shows the same as after a push.
`IPlatformService.IsStandalone` already tells the two kinds of installation apart.
