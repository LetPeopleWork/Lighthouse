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
| `Card`, `CardMove`, `CardState`, `WorkflowFile` | TI `Domain/Cards` | new, pure |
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
| `ConnectionMappingPanel.tsx` prints the tracker's code name | uses `nameOfTracker` |
| "Access" as the word for the sign-in choice, as in the sketch | said by the tracker; the others keep "Authentication" |
| `usageDataReporter.ts` and `EditConnection.tsx` | the map must name every tracker, so this one says "nothing": connecting it sends no event (D33) |
| Refresh findings: kind, log sentence, `refreshFindingSentences.ts` | F2-S3. One new kind; it concerns no setting, so the setting becomes optional |

## Reading the repository

One read does everything over one conversation with the host. LibGit2Sharp keeps the git part: what to ask for, and unpacking
the answer. **Every byte goes through .NET's own HTTP client.** The library has a documented place for this
(`RpcSmartSubtransport`, registered under a scheme of our own, so nothing else in the process changes). `GitOverHttp` is that piece.

ADR-303 planned something else after its second trial: a first request of our own, then the library's own network code on a thread
that is left behind when a server goes silent. A third trial, on 2026-12-31, on Linux with LibGit2Sharp 0.32.0, showed that the thread is not needed:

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
| Redirect to another address that ends like the one asked for (`/info/refs`) | refused, and the message names the address to enter. GitLab does this when `.git` is missing. |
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
  | Folder on this computer | folder, branch | Story #6983, offered only in Standalone and refused by any other server |
  | SSH | | not planned (D29) |

  HTTPS is there twice, because Lighthouse asks for every secret of a method again when the address changes, and an empty optional token would block that.
  The address is marked as the address (`IsAddress`), so the token never goes to a new one unasked.
- **Unit:** the user picks a workflow file. States and their categories come from it. The path of that file is the unit's
  query value. **All cards of the file count.** Item types are not used, as for Linear: since Epic #6474 a tracker either
  uses types, and then needs at least one, or has none (`ConnectionMapping`). A card's type is still shown.
- **Branch (optional):** empty means the default branch. Only this branch is fetched.
- **Keep a local copy (optional, off):** see "Large repositories". It arrives with F2-S5; the form does not show it before.
- **Retired states** are offered like the others, because old moves name them.

**Which files are workflow files:** every file called `workflow.md` whose header has `key` and `states`. The standard does
not say this yet (assumption A10). Two files with the same `key` are both refused and named.

A `sources` entry may name folders of this repository, with no branch or the connection's own. Anything else is refused with
a clear message.

## Hidden until the standard is settled (D33)

`Preview__KanbanAsCode` is a server setting, off unless it is set; a local development run (`IsDevEnvironment`) has it on.
It is not an Optional Feature, because those are listed in Settings and readable by every signed-in user.

- **Off:** neither list of trackers names it (`trackers` in GraphQL, `supported` in REST), and creating such a connection is
  refused in `ConnectionChanges.Create`, the one place both ways go through. `IOfferedTrackers` answers both questions.
  Today no such setting exists in the code; this is the first.
- **Existing connections keep working** when it is switched off again.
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

**Started was "the first time" before.** The standard says so too. The two differ only for a card that went back to a to-do state
and was started again: the standard counts from the first start, Lighthouse from the second, for every tracker. With a rule of its own this
tracker would show other numbers than Azure DevOps for the same item (P8). Closed is the same in both (assumption A7).

`sle`, `wip` and `blocked` are not used in this Epic. SLE is the most useful one to add next.

## Decisions

| # | Decision | Why |
|---|---|---|
| DE1 | Reuse the board picker; a workflow file is a "board". | It already fills in states and categories. |
| DE2 | An unreadable card is reported and keeps what Lighthouse stored for it. Its ID comes from the header or else from the file name. If neither gives one, this refresh removes nothing. | Lighthouse deletes stored items that a refresh does not name. One typing error would otherwise delete the item, its history and its place in a Delivery. |
| DE7 | A workflow file that is invalid or no longer there, a missing cards folder or a folder without cards fails the refresh. | Each would look like "everything was removed". Git cannot store an empty folder, so a folder without cards is a missing one. |
| DE3 | One read gives one answer: the items, and what could not be read, each with its ID if there is one and the reason. It is a small optional capability of a connector, `IUnreadableItemSource`, and `LeafItemDownload` uses it; the others stay as they are. | Asking a second time would fetch again and could see a newer commit. |
| DE9 | All network traffic goes through .NET's HTTP client. | See "Reading the repository". |
| DE4 | A state the unit does not list does not exist for it, without a warning. A stored item whose card moves there is removed. This includes a renamed state, until the unit's lists are changed. | The same rule as for every tracker. The cards carry their full history, so the dates come back with them. |
| DE5 | Every refresh reads all cards. | Reading them is quick. What takes time is the download, which the local copy solves. |
| DE8 | The features and their parents of one refresh are read from the same commit. | Otherwise a parent could be missing for one refresh. |
| DE6 | A wrong token and a missing repository get one message. | The host gives the same answer for both. |

## Safety

Only System Admins create connections, as today. The rules for addresses are in ADR-303. Files are read from the commit and
never from disk, so a path or link inside the repository cannot reach the server's own files. One card may have at most
1 MB. YAML aliases are limited. The token never appears in a log or message.

## Sketches (confirmed by the maintainer, 2026-12-31)

Connection, same form as the other trackers:

```
 Work tracking system   [ Kanban as Code (git Repo) ▾]
 Name                   [ Lighthouse backlog       ]
 Access                 [ HTTPS with access token ▾]
 Repository URL         [ https://github.com/…     ]
 Branch (optional)      [ default branch           ]
 Access token           [ ••••••••                 ]
 [ ] Keep a local copy (for large repositories)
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
| Cannot be read | "The repository was not found, or the token has no access to it." |
| Repository in the SHA-256 format | "This repository uses git's SHA-256 format, which Lighthouse cannot read yet. Use a repository in the SHA-1 format." |
| Invalid workflow file | "features/workflow.md cannot be used: state 'next' has no category." |
| Refresh fails | the last good data stays; the refresh history shows the failure, as today |
| Unreadable cards | in the refresh history: "2 cards could not be read: LH1-12 (status differs from its last move), LH1-40 (no title)." |

## What must always hold

| # | Law | Checked by |
|---|---|---|
| M1 | A stored item is removed only after a complete, valid read, and only when its card is gone or in a state the unit does not list | the model `models/keptItems.qnt`, and tests at the refresh: failing reader, unreadable card, card without an ID, missing or empty folder, broken workflow file |
| M2 | Readable cards plus reported cards are all `.md` files in the folders | property test |
| M3 | Started and Closed follow only from the moves and the unit's lists, by the shared rule | property test; the shared rule has its own tests |
| M4 | A card the checker accepts is readable here, and one it calls an error is not | one shared set of example files, used by both |

M1 holds in code because `LeafItemSync` removes what is not in `LeafItemDownload.RemoteFetch.StillOnTheTracker`. Today that set holds only what
was downloaded. With DE3 it also holds the IDs of unreadable cards, and everything stored when one of them has no ID. A failure throws, so
the sync never runs.

The model says which items one refresh may remove. No model is needed for the network: a read shares nothing with another read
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
| F2-S5 local copy | new (D27) |

### Steps inside F2-S1

F2-S1 is too large for one crafter and one reviewer at once: about 60 files, two new packages, and rules of three kinds (network, cards, refresh).
It stays one slice with one oracle, and is built in three dispatches. Every step is green and committed on its own. The tests of a later step are written
at its start, so no red test is committed.

| Dispatch | Step | Result |
|---|---|---|
| A | 1. Prefactoring: the picker's noun comes from the wizard entry; both lists of trackers ask `IOfferedTrackers` | nothing changes for a user |
| A | 2. Cards and workflow files, pure, with the example files (M2, M4) | not connected yet |
| A | 3. The reader with its limits, answers and the token rule (P5), and the two packages | not connected yet; CI shows Windows, macOS and the single-file build early |
| B | 4. The tracker, hidden: every backend list, the setting (P4), check, create, and the picker's answers (P1) | works over GraphQL and REST when the setting is on |
| B | 5. The refresh: `IUnreadableItemSource`, M1 and M3 (P2, P3) | a unit shows its cards |
| C | 6. The frontend lists, the form, the picker, no usage event; ADR-270 and `ARCHITECTURE.md` | complete |

The reviewer judges each dispatch, and the slice's oracle turns green with step 6.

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
`CreatingCheckingAndEditingConnectionsOverGraphQlTest`, `CommittedGraphQlSchemaTest`. The list `TrackerIntegrationMembership` names every new type.

**Frontend, the slowest component tests**

| File | Tests | Time | Plan |
|---|---|---|---|
| `ModifyTeamSettings.test.tsx` | 36 | 14.3 s | not touched |
| `CreateConnectionWizard.test.tsx` | 27 | 10.0 s | not extended; the rules of the form are in `connectionFormRules.test.ts` |
| `AdditionalFieldsEditor.test.tsx` | 43 | 5.1 s | step 6: "this tracker has additional fields" becomes a function, and its rows move to a `.test.ts` |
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
| A folder on the user's computer, with Standalone | its own Story #6983, after this one: the reader takes a path instead of an address |
| A folder on the machine of a shared server | refused. Anyone who may create connections could otherwise read files of the server. An operator could allow one folder in the configuration. |
| A folder without git | the standard allows it; it would be another small reader behind the same port |

A local repository is read at its last **commit**, not with unsaved work, so that it shows the same as after a push.
`IPlatformService.IsStandalone` already tells the two kinds of installation apart.
