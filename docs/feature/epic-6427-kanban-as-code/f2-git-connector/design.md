# Design F2: Lighthouse reads Kanban as Code cards from git

Story #6980. Decisions are in `../feature-delta.md`, the git choice is ADR-303. Status: accepted and built; proposed on 2026-12-24, checked against the code
and corrected on 2026-12-31, after Story #6967 moved the connections to GraphQL. Revised on 2027-01-01 for F2-S5: a git reader of our own
(D50) instead of a library. It describes F2 as it is after S5.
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
           (the last read, kept     (new, pure)
            for 10 minutes)          parse → check → moves
                       │
           our own git reader, over
           .NET's HTTP client
                       │
                  any git host
```

TI is `Modules/TrackerIntegration`, OS is `Modules/OrganisationSetup`, both in `Lighthouse.Backend`.

| Piece | Where | New or changed |
|---|---|---|
| `KanbanAsCodeConnector` | TI `Adapters/Connectors/KanbanAsCode` | new |
| `ICardRepositoryReader`: address, branch, token → the Markdown files of the newest commit, each with its path and header | the same folder | new driven port, so tests need no network |
| `GitCardRepositoryReader` and the parts of the git reader | the same folder | new, see "Reading the repository" |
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

Lighthouse reads git with a reader of its own (D50, ADR-303): no git library and no `git` program. **Nothing of a repository is ever written
to disk**, not even for a moment.

```
 1. Which commit is the newest?          one short request, every time, with this connection's address, branch and token
 2. Is a read of this commit kept?       yes → done
 3. Is somebody reading it right now?    yes → wait for that download
 4. The folders and file names           without the files
 5. The Markdown files                   in one request
 6. Keep the paths and headers of those  10 minutes after the last use, in memory
```

| Part | Its one job | |
|---|---|---|
| `GitCardRepositoryReader` | the port: steps 1 to 6 in their order, and the time limit | changed |
| `GitConversation` | requests over HTTP: the token, redirects, what each status means. It now works asynchronously, without a thread of its own | changed |
| `NewestCommit` | address, commit and what the server can do. Only the server's own answer makes one | new |
| `PacketLines` | git's line format: reads and writes it, and tells a refusal of the server from data | new |
| `ObjectFormat` | SHA-1 or SHA-256: the name, the length of an ID, the checksum | new |
| `PackedObjects` | unpacks an answer and finds an object by its ID | new |
| `Delta` | builds an object from another one and a list of changes | new |
| `RepositoryFolders` | walks the folders of a commit: path and ID of every Markdown file | new |
| `CommitDownload` | which question comes next (the table "What a server can do") | new |
| `ReadAllowance` | counts what a read takes, and ends it at the limit | new |
| `RecentReads` | the kept reads and the downloads that are running, at most two at once | new |
| `GitOverHttp` | | deleted, with the library |

None of these types leaves the folder of the connector. The port answers `CardRepositoryFiles`, as before.

**The answer of the port gets smaller.** `ReadAsync` stays as it is. `CardRepositoryFiles` now holds `CardFile`, the path with the header, and no longer
`RepositoryFile`, the path with the whole text. Its list of all paths in the repository goes. The reader calls `CardHeaderReader` for one file after the other.
The unpacked objects stay until the download ends, because others can build on them; after that no text of a file is left.
Nobody uses the text below a header, with one exception: a workflow file must have some. So `CardHeader.Readable` says only whether there is text below.
What is kept is then small because of its type, not because somebody remembers to cut it. `RepositoryFile` stays as what `CardHeaderReader` takes.

**Why no other paths.** They had one use: somebody types the path of a workflow file by hand, and the message says whether the file is missing or is no workflow file.
For a path that does not end in `.md` the second sentence is true either way ("src/app.cs is not a workflow file. A workflow file is called workflow.md, ..."), so `WorkflowFiles` now always says that one.
For `.md` files both messages stay as they are. Every Markdown file is kept, also one without a header, because such a file in a folder with cards is reported as unreadable.

### What a server can do

A server says at step 1 what it can do. We use git's older protocol (version 0), which every server speaks that we tried.

| The server | What happens |
|---|---|
| can leave files out (`filter`) and send only the newest commit (`shallow`) | steps 4 and 5. All five hosts of the trial do this |
| has `filter` but no `shallow` | step 4 brings the folders of the whole history, still without files; step 5 as above |
| has no `filter`, or sends the files although we did not want them | the newest commit comes as a whole. Nothing is missing then, so there is no step 5 |
| has `filter`, but refuses the request for single files, or the filter itself | the newest commit is asked for as a whole, or the whole branch without `shallow` |
| has neither `filter` nor `shallow` | the whole branch with its history |
| cannot send data and messages in one answer (`side-band-64k`), or does not answer like git | "The repository could not be read, because the server did not answer the way git expects." |

There is one rule behind the third row: step 5 asks only for Markdown files that did not come yet.

**When a smaller request is refused, and when the read ends.** An `ERR` line of git or a 4xx status means "not this request", and the larger one is sent once.
Four statuses are about the caller and not about the request: 401, 403, 404 and 429 end the read, and nothing larger is sent. So does every 5xx, and a broken connection.
What a server does not offer is never asked for. Azure DevOps does not say that it allows single files, yet it sends them; so we ask, and do not go by what it says.
The limits are the same for all rows.

**The format of an answer, in short.** Everything comes in lines of git, four hexadecimal digits with the length and then the content; `0000` ends a part.

| Part | What is in it, in this order |
|---|---|
| Step 1 | `# service=git-upload-pack`, `0000`, then one line per branch or tag: ID and name. The first also holds, after a zero byte, what the server can do. `0000` |
| Our question | one `want` line for each ID, the first with what we understand (`multi_ack` where it is offered, because Azure DevOps refuses a client without it), `deepen 1` and `filter blob:none` where they apply, `0000`, `done` |
| Start of the answer | only if we sent `deepen`: any number of `shallow <ID>` lines, then `0000`. Then always one line `NAK`, because we never say what we already have |
| Objects | lines whose first byte is the channel: 1 is data, 2 is progress and is skipped, 3 is an error and ends the read. `0000` ends it |

An `ERR` line can stand in the place of any line. Anything else is "did not answer the way git expects".

**All Markdown files, not only the cards.** Asking first for the workflow files and then only for the folders they name would save much in a repository
like Lighthouse (2,810 Markdown files, 18 MB to download, 54 MB of text). It costs one more round trip for everybody, and the port would have to know what a workflow file is.
Since a read is now kept, the download happens once per push and not once per unit. So: no. It can be added inside `CommitDownload` and the port if a real repository needs it.

### Unpacking

- **Where an object ends** is not searched for. `ZLibDecoder` of .NET 11 says how many bytes it used, and it checks the checksum. An object counts only when
  the decoder says "done" and wrote exactly the announced size. An empty object needs room for one byte, or the decoder reports an error.
  Tried with 20,000 made-up objects with other bytes behind them: no wrong end.
- **Every object is looked up by the ID we compute from its content**, never by one the server wrote next to it. An object that was changed on the way is therefore "not there".
  The checksum at the end of an answer is checked too. A file that is missing ends the read; it is never left out.
- **Before** a list of changes is unpacked, its announced size is counted, and before its result is built, the size the list announces for the result. Both must come out exactly.
- **Objects that build on others:** both kinds git knows, by position and by ID, also when the other one comes later. They are worked off from a list, without recursion,
  so a long chain cannot exhaust the stack.
- **Folders** are worked off from a list as well. Submodules are left out. A symbolic link is read as the short text it is in git, and never followed.

**SHA-256 repositories can be read.** Git has two formats for its IDs. The difference is one small type, `ObjectFormat`; the same trial program read a repository in both.
So the message "This repository uses git's SHA-256 format, which Lighthouse cannot read yet..." goes away, and with it what D40 says about it.

### The kept read

Several units often read the same repository, so the last read of a commit is kept for 10 minutes after its last use, and then dropped. **In memory only.**

| Question | Answer |
|---|---|
| What is it found by? | The address of the connection (scheme, host, port, path) and the ID of the commit |
| How can nobody get around the question to the server? | `RecentReads` can only be asked with a `NewestCommit`, and the only way to one is an answer the server gave to this connection, with its token, in this read. A refused connection has none. |
| Why the address, when a commit ID is unique? | Somebody could set up a server that names the commit of a repository they may not see, and would get its cards |
| Why not the token or the branch? | The server has just judged both |
| Is something old ever shown? | No. After a push the server names another commit |
| What is kept? | Path and header of each Markdown file, and nothing else. 1,269 made-up cards with ten moves each took about 10 MB |
| The limit? | 50 MB for all kept reads together. A read that does not fit is used and not kept, so the next one downloads again. Nothing fails. Room comes back as soon as another one is dropped |

**Reads at the same moment with the same token share one download.** Looking for a kept read, joining a download and starting one is a single step under one lock.
A finished download is kept and taken off the list in one step too, so nobody can slip through in between.

| What happens | The one who started it | The others |
|---|---|---|
| Somebody cancels | stops waiting at once | nothing changes for them |
| All of them cancel | | the download goes on to its end, for 60 seconds at most, and is kept for the next one |
| The download fails | gets the reason | get the same reason. Nothing is kept, and the next read starts a new one |
| Somebody has another token | | that reader starts its own download. What is kept afterwards is for both |

**Why only with the same token.** "The token has no access" or "too many requests" can be true for one token only. So nobody waits for a download with somebody else's token, and every reason somebody
gets is about their own. Units of one connection always share. Two connections to one repository download twice only if they read at the same moment, and the limit of two downloads holds for them too.
The token is compared in memory as long as the download runs, and never written to a log. The other way, to let a reader who got somebody else's reason try again on its own, needs a second round and a rule for when it stops.

The download belongs to nobody who waits: it has its own HTTP client, its own time limit and no cancellation from outside. Lighthouse ends it when it stops.
This is simpler than counting who still waits, and somebody who cancels and tries again meets the download that is already running.

**What exists and was not used:**

| | Why not |
|---|---|
| `Cache<TKey, TValue>` of Lighthouse, used for the metrics | no limit on its size, and it drops something old only when somebody asks for it again |
| `HybridCache` of .NET | a further package. It shares downloads, but counts the 10 minutes from the download and not from the last use, and would also write to a shared cache (Redis) if one is set up |
| `IDistributedCache` | leaves the process |

**Used: `MemoryCache` of .NET**, an own one inside `RecentReads`, with a size limit. It is part of ASP.NET Core, so there is no new package.
By itself it removes old entries only when somebody uses it. So each entry ends with a timer that starts again at every use; the timer takes the clock of Lighthouse (`TimeProvider`),
and a test can move it. Tried: the entry goes at the minute, without anybody asking.

### Limits

| Limit | Value | When it is reached |
|---|---|---|
| Time | 60 seconds for the first question, 60 for the download. Waiting for a free place does not count | "Reading the repository was not finished after 60 seconds, so Lighthouse stopped. ..." |
| Size of one read | 200 MB, counted together: everything in the table below | "Reading the repository needs more than 200 MB, so Lighthouse stopped. ..." |
| Downloads at once | two in one Lighthouse process | the next one waits |
| Kept reads | 50 MB together | see above |
| One card | 1 MB, and 10,000 values in its header | the card is reported as unreadable |

**Everything is counted before it is built**, so a small answer cannot ask for much memory. There is one count, it only grows, and the read ends as soon as it is over the limit.

| What the reader builds | What is counted, and when |
|---|---|
| Bytes of an answer, also the list of branches and tags | as they arrive, in pieces of at most 64 KB. They are kept in such pieces, never in one block that doubles |
| One line of git | nothing more: it has at most 65,520 bytes. Of the branches and tags only the wanted ID is kept |
| The list of objects | nothing is reserved for the number an answer announces. 200 bytes for each object when it begins |
| An object | its announced size, before the memory for it is taken |
| An object made from changes | the announced size of the changes, then the announced size of the result, each before its memory is taken. The object it builds on is there already and is not copied |
| An entry in a folder | 200 bytes each time it is walked over, also for a file that is no Markdown. This ends a folder that contains itself under many names |
| A path | 200 bytes, and two bytes for each character of the **full** path, before it is put together. The same for the path of a folder on the way, so a deep chain of long names ends here |
| Our question for the files | its length, 50 or 74 bytes for each ID, before it is written |
| Text and header of a file | the text needs nothing that lasts: one file at a time, and none over 1 MB. A header is limited before it is built (10,000 values, 1 MB of text), so at most about 15 MB exist for a moment, copies included, before what is kept of it is counted |

What a kept read weighs against the 50 MB is the last part of the same count: for each Markdown file 200 bytes, its full path and its header.
There is no extra limit for chains or depth, because nothing there is recursive.

The number stays 200 MB, but it counts something else than in F2-S1, where it was the download. Lighthouse's own repository, 192 MB to fetch until now, needs about 80 MB by this count.
A server without `filter` can send less than before: a commit whose files are about 100 MB packed or unpacked is the end there.
The old sentence, "The repository is larger than 200 MB", would be wrong for a repository of 120 MB, so it becomes the one above.

**Memory.** One process refreshes its units one after another (the update queue), so many units do not mean many downloads.
Connection checks and workflow pickers come on top, and two downloads at once are the most.

| | Memory |
|---|---|
| A repository with about 1,300 cards | a few MB while reading, about 10 MB kept |
| Lighthouse's own repository | about 170 MB while reading, about 1 MB kept |
| The worst case, two hostile servers and everything kept full | about 450 MB |

Each instance of Lighthouse has its own kept reads and limits.

### What each answer means

| Answer | Result |
|---|---|
| 200 and git's own content type | go on |
| 401, 403, 404 | "The repository was not found, or the token has no access to it." |
| 429, too many requests | "The server ... answered with the error 429. Try again later." Until now it was the sentence above, which is wrong here |
| Redirect to another address that ends like the one asked for (`/info/refs`) | refused, and the message names the address to enter: scheme, host and path only. A user name, a query and a fragment are cut off, because the host chose that text and it could hold a secret. An address that is not `https` is not named; the answer is then the one for 401. GitLab redirects like this when `.git` is missing. |
| Any other redirect | the same as 401. Azure DevOps sends a caller without a token to its sign-in page. |
| 200 with something else | "This address is not a git repository." |
| No answer in time, or too much of it | refused, and the message names the limit |
| The connection breaks off | "The server ... could not be reached, or the connection to it broke off. ..." |
| No commit, or the branch is missing | refused, and the message names the branch |

**What changes against F2-S1 for somebody who uses it:** the SHA-256 message is gone, and so is the one about a folder for temporary files; the sentence about the size is a new one;
"too many requests" gets the sentence for errors of a server; and a typed path that does not end in `.md` always "is not a workflow file", also when nothing is there.
All other messages and rules stay: the token, redirects, silent servers, and a cancelled refresh that ends at once.

**The token (P5).** It is put on requests to the configured address and on no other. Redirects are never followed, so there is no second host.
With a token only `https` is accepted; this is checked before the first request. Messages are ours: they carry the
host and never the token, a header or the words of a server. An address with a user name or password in it is refused.
The token is not part of what a kept read is found by, and is not kept with it. Only a running download knows its token.

**Tried on 2027-01-01:** a private repository with a read-only token on GitHub and on Azure DevOps (numbers in ADR-303). **Not tried:** a real token on GitLab and Bitbucket, and real servers without `filter`. Windows, macOS and the single-file build have no native
part any more; CI runs the tests on them.

## What the user sets up

- **Connection:** how the repository is reached (D30), with the fields that belong to it. This is the sign-in choice every
  tracker already has, so a new way in is one more entry and no new form:

  | Choice | Fields | When |
  |---|---|---|
  | HTTPS, no sign-in | address, branch | this Story |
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
| DE9 | All network traffic goes through .NET's HTTP client. | It stops at the limit when a server is silent, follows no redirect, and uses the machine's certificates and proxy. |
| DE10 | A git reader of our own, behind the unchanged `ReadAsync`. | Only so can we ask for the cards alone. The library fetches everything and has no setting for it (D50). |
| DE11 | The last read of a commit is kept for 10 minutes after its last use, in memory, and the server is asked first every time. | Several units often read the same repository. Nothing old is shown, and a connection without access gets nothing. |
| DE12 | A download belongs to nobody who waits for it. | Nobody fails because somebody else cancelled. |
| DE13 | The port hands out path and header of each Markdown file: no texts, and no other paths. | Nobody uses the text, and it is most of the memory. The other paths served one message only. |
| DE14 | A running download is shared only between readers with the same token. | A reason such as "no access" may be true for one token only. |
| DE4 | A state the unit does not list does not exist for it, without a warning. A stored item whose card moves there is removed. This includes a renamed state, until the unit's lists are changed. | The same rule as for every tracker (D46). The cards carry their full history, so the dates come back with them. |
| DE5 | Every refresh reads all cards. | Reading them is quick: 0.3 seconds for 1,269 cards. What takes time is the download, and that is needed once per push. |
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
never touch the disk, so a path or link inside the repository cannot reach the server's own files. One card may have at most
1 MB, and its header at most 10,000 values with every YAML alias counted as often as it is used. The token never appears in a log or message.

## Sketches (confirmed by the maintainer, 2026-12-31)

The checkbox "Keep a local copy" of the first version is gone. **F2-S5 changes nothing on the screen**; only the sentences named in "What each answer means" change.
Loading and failure look as in F2-S1.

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
| M5 | Unpacking gives back exactly the objects that were packed, whole or as changes to another one, in both formats | property test `PackedObjectsTest` |
| M6 | An answer that is cut, changed or padded is refused, or gives the same files; it never gives others, and never a crash | property test `PackedObjectsTest` |
| M9 | Nothing is built before it is counted | `ReadAllowanceTest`, `PackedObjectsTest` and `RepositoryFoldersTest`, one row per row of the table in "Limits". One is a chain of 5,000 folders with names of 1,000 characters: refused before the paths are built |
| M7 | Whoever gets files gets those of the commit its own server named in this very read | the model `models/recentReads.qnt`, `RecentReadsTest`, and a test at the reader with a server that refuses after the first read |
| M8 | Nobody fails because somebody else cancelled, or gets a reason that belongs to another token; one commit is not downloaded twice at the same moment with the same token; a failed download is not kept | the same model and `RecentReadsTest` |

M1 holds in code because `LeafItemSync` removes what is not in `LeafItemDownload.RemoteFetch.StillOnTheTracker`. Today that set holds only what
was downloaded. For this tracker it is what `CardFolder` says stays. A failure throws, so the sync never runs.

The model says which items one refresh may remove, also when a header or a file name holds a wrong ID. Its three rules hold up to 4 steps, and each of six
wrong versions fails; the run is in `models/keptItems.results.txt`.

**A second, small model for the kept reads.** Readers now share a download and a kept read, and push, cancel and lose access at any moment. That is few rules and many orders, which a test
with a clock covers badly and a model well. `models/recentReads.qnt` has three readers, two of them with the same token or with two, two servers (one of them hostile) and two commits. Its six rules hold in every order of up to
6 steps and in 20,000 random runs of 12. Each of eight wrong versions fails, such as a key without the address, a download that ends with the one who started it, or one that is shared across tokens
(`models/recentReads.results.txt`). It does not cover time, the two limits, or whether the code really takes one lock; `RecentReadsTest` does, with a clock it moves by hand.
It makes no claim that a read ends: the time limit does that, and a test shows it. Unpacking has no model. It is a pure function, and the property tests cover it.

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
| A copy on disk | No (D50). It needs storage, cleaning up and care with several instances |
| A cache in memory, with one shared download | Yes, but only behind the question for the newest commit (DE11) |
| Counting who still waits, and stopping a download when nobody does | No. One more race, and it only saves the rest of a download that is limited anyway |
| A type as proof (`NewestCommit`) | Yes, nobody gets to a kept read without the server's answer |
| A git library | No (ADR-303) |
| Domain events | None new; a refresh raises the same ones |
| Our own first request, then a thread that may be left behind | No. A silent server would hold a thread for as long as the process runs, and a limit on such threads would then lock the repository out |

## Slices

| Slice | Change against DISCUSS |
|---|---|
| F2-S1 lowest level | the trial of the git library came first and passed on Linux (D42); Windows, macOS and the single-file build follow in CI. M1 is part of this slice. |
| F2-S2 levels above | none |
| F2-S3 unreadable cards | only shows them; keeping their data is already in S1 |
| F2-S4 comparison with ADO | needs F1 |
| F2-S5 only the cards are downloaded | new (D50); built right after F2-S1 |

### Steps inside F2-S1 (built)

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

The reviewer judges each dispatch. CI shows Windows, macOS and the single-file build after step 6.

**Several types in one file.** Of the backend files that step 1 to 6 touch, only `Tracker.cs` holds two types that are not variants of one: the enum and its
mapping. It is split first. `ConnectionChangeOutcome.cs` and `LevelReach.cs` hold variants, and `LeafItemDownload.cs` a record nested in its class. They stay.

### Steps inside F2-S5

About 25 files. One slice with one oracle, built in two dispatches. Every step is a commit that builds and passes.

**The oracle** is `OnlyTheCardsAreDownloadedTest`, at the service port with the small git server of F2-S1. The repository also holds a picture that is larger than all cards together.
It looks at what the server was asked and how many bytes it sent: choosing a workflow file and refreshing stays far below the size of the picture; a second unit causes one short question and no download;
after a push there is one new download and the changed card; a second git server without `filter`, at another address and therefore without a kept read, sends the picture too and gives the same cards; and after the server takes the access away the refresh fails, although the read is still kept.

| Dispatch | Step | Result |
|---|---|---|
| A | 1. Prefactoring: the answer of the port holds `CardFile`, and `CardHeader.Readable` says only whether there is text below the header | nothing changes for a user |
| A | 2. `PacketLines`, `ObjectFormat`, `Delta`, `PackedObjects`, `RepositoryFolders`, `ReadAllowance`, all without network, with M5, M6 and M9 | not connected yet |
| B | 3. `NewestCommit`, `CommitDownload`, the asynchronous `GitConversation`, and the reader on top. LibGit2Sharp, `GitOverHttp`, the temporary folder, the two messages and the list of all paths go | only the cards are downloaded |
| B | 4. `RecentReads` and the two downloads at once, with M7 and M8 | the oracle is green |

Step 3 also removes the package from `Lighthouse.Backend.csproj`, the four `packages.lock.json` files follow, and `NOTICE` loses the paragraph about libgit2 with its sentence "One of them has a license ...".
`IncludeNativeLibrariesForSelfExtract` in the build **stays**: SQLite needs it. The lists of types in `TrackerIntegrationMembership` and `TrackerIntegrationConnectorsLayoutArchUnitTest` follow.

**The approved tests of F2-S1 change in two places,** so their approval is renewed: the row about SHA-256 in `AConnectionToACardRepositoryTest` turns from a refusal into a repository that can be connected, and the
small git server gets a switch for `filter`. That file holds four types. The acceptance designer first moves `CardRepositoriesAtThePortTest`, `GitHost` and `CardRepository` into files of their own, in a commit before the rest.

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

### F2-S5: how the tests get a repository

- **The unpacking** gets bytes from a small writer in the tests (`PackWriter`, `ZLibStream` and a checksum): it packs made-up objects, whole and as changes to others, in any order and in both formats.
  The made-up objects are the expected result, so the test does not repeat the code it checks. Seeds, 200 cases and shrinking come from `SeededProperty`.
- **The reader and the oracle** keep real repositories made by the `git` program, as today. Every developer machine and every CI runner has it. So git itself says whether we speak its language.
- **Not** the library as a package for tests: it brings the native files back, and no test uses it today. **Not** bytes recorded once: nobody can read or change them.

| Rule | Lowest layer that proves it |
|---|---|
| Lines, objects, changes, folders, limits, both formats | unit, without network |
| What to ask which server | unit: `CommitDownload` against answers made in the test, one row per row of "What a server can do" |
| Kept reads, sharing, cancelling, 10 minutes, 50 MB | unit: `RecentReadsTest`, with a download the test ends by hand and a clock it moves |
| Token, certificate, redirect, silent server | the reader against a server on this machine, as today |
| One user's way through all of it | the oracle at the service port |

No new test starts a web host or a container, or reaches the network.

Timings on one machine, 2027-01-01, Debug; the first test of a class that opens a database pays for the template:

| Class | Tests | Time | Plan |
|---|---|---|---|
| `GitCardRepositoryReaderTest` | 35 | 4.4 s | 2.5 s are two tests that wait for the time limit. The limit takes its time from `TimeProvider`, so they move the clock instead. The rows about the temporary folder and the SHA-256 refusal go, and the two about the size move to `ReadAllowanceTest` |
| `CardRepositorySizeLimitTest` | 2 | 0.2 s | becomes `ReadAllowanceTest` and a row in `RepositoryFoldersTest`, without git |
| `AConnectionToACardRepositoryTest` | 7 | 10.0 s | 7.6 s are the first test, which pays for the template; stays at the service port |
| `AUnitShowsItsCardsTest` | 9 | 12.5 s | the same, 8.8 s; stays |

No class in this area starts a web host.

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

F2-S5 adds one word with its step 4: **Kept read**, the paths and headers of the Markdown files of one commit, in memory until 10 minutes after the last use, and found only with the server's answer.
Nothing in the two documents becomes wrong: neither names the library.

F2-S1 also changes: the capability row (`IUnreadableItemSource`), the level-reach row, "address of a connection", the context map's row for trackers
(git hosts are a new external side), and row 1 of the module table in `ARCHITECTURE.md` §4 (six connectors).

## Large repositories

Only the file names and the Markdown files are downloaded, so code, pictures and a long history cost nothing.

| Repository | Before (F2-S1) | Own reader, in the trial |
|---|---|---|
| Lighthouse itself: 14,726 files, 2,810 of them Markdown | 26.0 s, 192 MB | 5.4 s, 18 MB |
| `kanban-as-code`: 38 files | 0.6 to 0.7 s, 90 kB | 0.6 to 0.7 s, 18 kB |

The next unit that reads the same commit within 10 minutes costs one question, which took 0.2 to 1.1 seconds.

**What is still too large** is a repository with very much Markdown, or a large one on a server without `filter`. The way out is in the message: keep the cards on a branch of their own
and name that branch in the connection.

## Later: writing back (own Epic, D5)

Nothing in this design stands in the way. What it would look like:

- The port exists: `IWriteBackTarget` gets all updates of a round at once. That fits git, because one round becomes **one
  commit** and one push, not one per card.
- Lighthouse changes only its own lines in a card, under one field such as `forecast`, and leaves every other byte alone.
  It uses the same line rules as the `card` command (F3). It writes only values that changed and no "updated at", so a
  quiet day makes no commit.
- **Our reader cannot write, and that is not a small addition.** What is there: the conversation, the line format, both ID formats and the folders, which we download anyway. What is missing:
  the full text of the cards to change, because only headers are kept; making the new file, folders and commit; packing them; and the other half of the protocol (`git-receive-pack`) with its answers.
  A library would bring all of that. So that Epic starts by choosing again between our own code and a library for writing only.
- If the push is refused because someone was faster, Lighthouse reads again and repeats it, at most three times.
- It needs a token that may write, and a branch that accepts direct pushes. Validation checks both.
- To decide then: the field names (F-2 and F-3 of the standard), whether forecasts in the card are too noisy and belong in
  a file of their own, and who the commit's author is.

## Later: a repository on the same machine

| Case | Today's design |
|---|---|
| A git server in the company network | works, it is a normal `https` address |
| A folder Lighthouse can reach (D48) | its own Story #6983, see below |
| A folder on the machine of a shared server | refused. Anyone who may create connections could otherwise read files of the server. An operator could allow one folder in the configuration. |
| A folder without git | the standard allows it; it would be another small reader behind the same port |

**Without the library Story #6983 is more work.** The library would have read a folder with a few lines. Our reader knows git's conversation, not how git stores a repository on disk:
the branches (two formats, and a third, newer one), single objects, packed files with their index, and working copies that point to another folder.
Unpacking, IDs, folders and the kept read can be used again. To decide there: write that part, run the `git` program where it is installed, bring a library back for folders only,
or read the files as they lie in the folder, without git and with unsaved work.

A local repository is read at its last **commit**, not with unsaved work, so that it shows the same as after a push.
`IPlatformService.IsStandalone` already tells the two kinds of installation apart.

## Our cards compared with the real board (2027-01-01)

Done once by hand, read-only, on all items of our Azure DevOps project. The automatic test with made-up data is
`TheSameNumbersAsAzureDevOpsTest`.

| Level | Items | Same start and finish |
|---|---|---|
| Initiatives | 4 | 4 |
| Epics | 123 | 121 |
| Features and bugs | 1,137 | 1,137 |

- Every item that is not deleted or Removed has exactly one card, and no card is without an item.
- The two Epics finish earlier as a card: the card counts from the board column *Released*, Azure DevOps from the state *Closed*.
  `mapping.yaml` wants it so.
- Seven Epics are in another to-do step, because the cards follow the board column and not the state. The category is the same.
- Three cards have no parent, because their parent was deleted in Azure DevOps.
- 29 items have more than 200 changes. Until `fix(azuredevops): the whole history of an item is read`, Lighthouse read only the
  first 200 of them.
