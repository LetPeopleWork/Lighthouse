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

The branch is the default branch of the repository. A `sources` entry may name folders in the same repository; one that
names another repository or branch is refused with a clear message.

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
 Work tracking system   [ Kanban as Code          ▾]
 Name                   [ Lighthouse backlog       ]
 Repository URL         [ https://github.com/…     ]
 Access token (optional)[ ••••••••                 ]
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
| Local copy or cache | No (ADR-302) |
| Domain events | None new; a refresh raises the same ones |

## Slices

| Slice | Change against DISCUSS |
|---|---|
| F2-S1 lowest level | starts by trying the git library in Standalone on Windows, macOS and Linux. If one fails, the git choice is reopened before anything else is built. |
| F2-S2 levels above | none |
| F2-S3 unreadable cards | none |
| F2-S4 comparison with ADO | needs F1 |

## Tests in the area

Slow classes that start a host and cover connections: `ConnectionDefaultsAcceptanceTest`,
`ConnectionFieldChangeAcceptanceTest`, `ServiceNowConnectionAcceptanceTest` and the connection wire contracts. F2 adds to
none of them. Their cost and any move are planned at the start of DELIVER from the then latest CI timings.

## Open, for the maintainer

| # | Question | Proposal |
|---|---|---|
| O3 | Free or Premium? | Free. It helps the standard spread, and existing Premium features work on top. |
| O4 | What is the connector called in the list? | "Kanban as Code" |
