# Design F2: Lighthouse reads Kanban as Code cards from git

Story #6980. Decisions are in `../feature-delta.md`, the git choice is ADR-302. Status: proposed, 2026-12-24.
**Paradigm:** object-oriented, as in the backend. **Contexts:** Tracker integration, plus one finding kind in Work Items.

## Shape

```
 Connection page        Unit set-up (board picker)        Refresh
       │                        │                            │
       ▼                        ▼                            ▼
 IWorkTrackingConnector   IBoardInformationProvider   IFeatureSource      ← ports, all exist
       └────────────────────────┼────────────────────────────┘
                                ▼
                    KanbanAsCodeConnector  (new)
                       │                │
             CardRepositoryReader   card and workflow model (new, pure)
             (new, LibGit2Sharp)    parse → check → dates and moves
                       │
                  any git host
```

| Piece | New or changed |
|---|---|
| `KanbanAsCodeConnector`, in `Adapters/Connectors/KanbanAsCode` | new |
| `ICardRepositoryReader`: address, token → the text files of the newest commit | new driven port, so tests need no network |
| Card and workflow model | new, pure |
| `WorkTrackingSystems.KanbanAsCode` | new, added at the end because the number is stored |
| Factory, sign-in methods, unit set-up schema (backend and its frontend twin), `LevelReach` (every level), `ProposedItemTypes`, `SupportedConnectionDefaults` (none), wizard list | one new entry each |
| Database | no migration |
| Domain events, roles, forecasting, metrics | unchanged |

## What the user sets up

- **Connection:** the repository address and an optional access token. The token is stored encrypted like every other
  tracker secret, and has to be entered again when the address changes, as today.
- **Unit:** the user picks a workflow file. States and their categories come from it. The path of that file is the unit's
  query value. Item types stay optional: without any, all cards count.

- **Branch (optional):** empty means the default branch. Only this branch is fetched.
- **Keep a local copy (optional, off):** see "Large repositories".

A `sources` entry may name folders in the same repository; one that names another repository or branch is refused with a
clear message.

## From card to work item

| Lighthouse | Card |
|---|---|
| Reference id, name, tags, order | `id`, `title`, `labels`, `order` |
| Type | `type`, or `Card` if there is none |
| State | the `name` of the state, or its `id` |
| History | `transitions`, always complete |
| Created | first transition |
| Started | first time in a doing state |
| Closed | first time in a done state since it was last outside one (assumption A7) |
| Parent | `parent`, looked up in every workflow file of the repository |
| Dependencies | `dependencies` |
| Link | `url`, only `http` and `https` |

`sle`, `wip` and `blocked` are not used in this Epic. SLE is the most useful one to add next.

## Decisions

| # | Decision | Why |
|---|---|---|
| DE1 | Reuse the board picker; a workflow file is a "board". | It already fills in states and categories. |
| DE2 | An invalid card is left out and reported. An invalid workflow file fails the refresh. | One bad card must not hide the others. Without states nothing can be read, and an empty answer would delete the stored items. |
| DE3 | Unreadable cards are reported by a separate small capability that the refresh asks after the download. | Findings travel on work items today, and an unreadable card has none. The other connectors stay as they are. |
| DE4 | A state in the workflow that the unit does not know is reported too. | Renaming a state would otherwise make its cards disappear without a word. |
| DE5 | No update of only the changed cards. | A full read takes about a second. |
| DE6 | A wrong token and a missing repository get one message. | The host gives the same answer for both. |

## Safety

Only System Admins create connections, as today. Addresses follow ADR-302. Files are read from the commit and never from
disk, so a path or link inside the repository cannot reach the server's own files. YAML aliases are limited. The token never
appears in a log or message.

## Sketches (to confirm at the start of DELIVER)

Connection, same form as the other trackers:

```
 Work tracking system   [ Kanban as Code (git Repo) ▾]
 Name                   [ Lighthouse backlog       ]
 Repository URL         [ https://github.com/…     ]
 Branch (optional)      [ default branch           ]
 Access token (optional)[ ••••••••                 ]
 [ ] Keep a local copy (for large repositories)
                                   [ Validate ] [ Save ]
```

Unit set-up, the existing picker with its own noun:

```
 Select Workflow
 Workflow  [ features/workflow.md (LH)            ▾]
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
| Invalid workflow file | "features/workflow.md cannot be used: state 'next' has no category." |
| Refresh fails | the last good data stays; the refresh history shows the failure, as today |
| Unreadable cards | in the refresh history: "2 cards could not be read: LH-12 (status differs from its last move), LH-40 (no title)." |

## What must always hold

| # | Law | Checked by |
|---|---|---|
| M1 | A failed or partial read never removes stored items | test at the refresh service with a failing reader |
| M2 | Readable cards plus reported cards are all cards in the folders | property test |
| M3 | Started and Closed follow only from the moves and their categories | property test |
| M4 | A card the F1 checker accepts is readable here, and one it calls an error is not | one shared set of example files, used by both |

M4 matters because the rules exist twice, in Python and in C#. The example files live in `kanban-as-code`; Lighthouse
keeps a copy with the version it came from. No state model is needed: a read has one writer and keeps nothing.

## Patterns weighed

| Pattern | Decision |
|---|---|
| Ports and adapters | Yes, as for every tracker |
| Small capability interfaces | Yes, for unreadable cards (DE3) |
| Value objects for card, state and move | Yes, they make an invalid card impossible to pass on |
| Local copy | Only as an option of the connection (D27) |
| Domain events | None new; a refresh raises the same ones |

## Slices

| Slice | Change against DISCUSS |
|---|---|
| F2-S1 lowest level | starts by trying the git library in Standalone on Windows, macOS and Linux. If one fails, the git choice is reopened before anything else is built. |
| F2-S2 levels above | none |
| F2-S3 unreadable cards | none |
| F2-S4 comparison with ADO | needs F1 |
| F2-S5 local copy | new (D27) |

## Tests in the area

Slow classes that start a host and cover connections: `ConnectionDefaultsAcceptanceTest`,
`ConnectionFieldChangeAcceptanceTest`, `ServiceNowConnectionAcceptanceTest` and the connection wire contracts. F2 adds to
none of them. Their cost and any move are planned at the start of DELIVER from the then latest CI timings.

## Large repositories (D27)

A repository that holds only cards stays small. Cards next to code do not: Lighthouse's own repository is 269 MB, and the
git library fetches the whole history of a branch.

1. **Name the branch.** With the cards on a `kanban` branch of their own, as the standard suggests, only that branch is
   fetched, however large the code is. This is part of F2-S1.
2. **Keep a local copy** (F2-S5). Lighthouse keeps the fetched repository in its data folder and later fetches only what is
   new. The copy is only a cache: if it is missing or damaged it is fetched again, each instance has its own, and it goes
   away with the connection or when the option is switched off. It holds the customer's files unencrypted, which the help
   text says.

Without a copy a fetch stops at 60 seconds or 200 MB, and the message names both ways out. With a copy the first fetch may
take 10 minutes and has no size limit.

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
| A folder on the user's computer, with Standalone | not in this Epic, small to add: the reader takes a path instead of an address. The trial read one in 42 ms. |
| A folder on the machine of a shared server | refused. Anyone who may create connections could otherwise read files of the server. An operator could allow one folder in the configuration. |
| A folder without git | the standard allows it; it would be another small reader behind the same port |

A local repository is read at its last **commit**, not with unsaved work, so that it shows the same as after a push.
`IPlatformService.IsStandalone` already tells the two kinds of installation apart.
