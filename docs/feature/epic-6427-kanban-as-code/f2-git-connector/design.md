# Design F2: Lighthouse reads Kanban as Code cards from git

Story #6980. Decisions are in `../feature-delta.md`, the git choice is ADR-303. Status: proposed, 2026-12-24.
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
| Backend lists of trackers: both factories, module registration, `AuthenticationMethodKeys`, `AuthenticationMethodSchema`, `DataRetrievalSchemaDto`, `LevelReach` (every level), `ProposedItemTypes`, `SupportedConnectionDefaults` (none), `WizardsController`, `UsageDataWorkTrackingSystem` | one new entry each |
| Frontend lists of trackers: `WorkTrackingSystemType`, `nameOfTracker`, `DataRetrievalSchemaDefaults`, `DataRetrievalWizardRegistry`, `TRACKERS_WITHOUT_ITEM_TYPES`, `AdditionalFieldsEditor`, `UsageData`, `usageDataReporter` | one new entry each |
| The picker's noun, today only "Board" or one other word in `CreateWizardShell` and `GeneralSettingsComponent` | comes from the wizard entry, so "Workflow" fits |
| Refresh findings: kind, log sentence, `refreshFindingSentences.ts` | one new kind; it concerns no setting, so the setting becomes optional |
| Database | no migration |
| Domain events, roles, forecasting, metrics | unchanged |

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
  query value. Item types stay optional: without any, all cards count.
- **Branch (optional):** empty means the default branch. Only this branch is fetched.
- **Keep a local copy (optional, off):** see "Large repositories".

**Which files are workflow files:** every file called `workflow.md` whose header has `key` and `states`. The standard does
not say this yet (assumption A10). Two files with the same `key` are both refused and named.

A `sources` entry may name folders of this repository, with no branch or the connection's own. Anything else is refused with
a clear message.

## Hidden until the standard is settled (D33)

`Preview__KanbanAsCode` is a server setting, off unless it is set; a local development run (`IsDevEnvironment`) has it on.
It is not an Optional Feature, because those are listed in Settings and readable by every signed-in user.

- **Off:** `supported` does not list the tracker, and creating such a connection is refused.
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
| Started | first time in a doing state of the unit |
| Closed | first time in a done state of the unit since it was last outside one (assumption A7) |
| Parent | `parent`, looked up in every workflow file of the repository |
| Dependencies | `dependencies` |
| Link | `url`, only `http` and `https` |

`sle`, `wip` and `blocked` are not used in this Epic. SLE is the most useful one to add next.

## Decisions

| # | Decision | Why |
|---|---|---|
| DE1 | Reuse the board picker; a workflow file is a "board". | It already fills in states and categories. |
| DE2 | An unreadable card is reported and keeps what Lighthouse stored for it. Its ID comes from the header or else from the file name. If neither gives one, this refresh removes nothing. | Lighthouse deletes stored items that a refresh does not name. One typing error would otherwise delete the item, its history and its place in a Delivery. |
| DE7 | An invalid workflow file, a missing cards folder or a folder without cards fails the refresh. | Each would look like "everything was removed". Git cannot store an empty folder, so a folder without cards is a missing one. |
| DE3 | One read gives one answer: the items, the IDs to keep, and what could not be read. It is a small optional capability of a connector; the others stay as they are. | Asking a second time would fetch again and could see a newer commit. |
| DE4 | A state the unit does not list does not exist for it, without a warning. This includes a renamed state, until the unit's lists are changed. | The same rule as for every tracker. The cards carry their full history, so the dates come back with them. |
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
| M1 | A stored item is removed only when its card is gone from a complete, valid read | tests at the refresh service: failing reader, unreadable card, card without an ID, missing or empty folder, broken workflow file |
| M2 | Readable cards plus reported cards are all cards in the folders | property test |
| M3 | Started and Closed follow only from the moves and the unit's lists | property test |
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
| F2-S1 lowest level | starts by trying the git library: in Standalone on Windows, macOS and Linux, with a token on GitHub, GitLab and Azure DevOps, with a redirect, and with a server that stops answering. If one fails, the git choice is reopened before anything else is built. M1 is part of this slice. |
| F2-S2 levels above | none |
| F2-S3 unreadable cards | only shows them; keeping their data is already in S1 |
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
