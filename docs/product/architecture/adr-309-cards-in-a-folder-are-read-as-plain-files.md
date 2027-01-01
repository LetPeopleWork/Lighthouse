# ADR-309: Cards in a folder are read as plain files, without git

**Status**: Proposed (decided by the maintainer 2027-01-01, Epic #6427, Story #6983)
**Relies on**: ADR-303, which left this open

## Context

Lighthouse shall read Kanban as Code cards from a folder it can reach: in Standalone, in Docker with a mounted folder, and on a server, for example from a network drive.
The Story first asked for the last commit of a git repository. The reader of ADR-303 knows how git talks over the network, not how it stores a repository on disk.

The standard says that a tool needs nothing but the files, and that no reader has to speak git: a card holds its own history.

## Decision

1. Lighthouse reads **the Markdown files as they lie in the folder**. Git is not needed, and a repository is a folder like any other. `.git` is skipped.
2. So cards count before they are committed, and there is no branch to choose. Who wants only what is committed and pushed uses https.
3. Only the reading differs from https. Everything after it is the same code.
4. A System Admin allows folders in the app. Only those and the folders below them are read.
5. Lighthouse only reads, for now. Whoever owns the folder keeps it up to date.

## Rejected

- **Our own reader for git's files on disk.** A throwaway program of 76 dense lines gave the same files as git in 13 layouts, and read 2,810 Markdown files in under half a second. So it is possible, but it means four or five classes of git's format,
  five layouts to refuse, and it shuts out everybody without git. Its gain is that nobody ever sees half of a `git pull`. That was judged not worth it: the next refresh puts it right. It can be added later as one more way in.
- **The `git` program.** Up to 94 MB more in an image of 678 MB, missing for some Standalone users, and it refuses folders of another user.
- **A git library (LibGit2Sharp).** About 22 MB of native files for every platform, just after it was taken out.
- **Removing an item only when its card is missing twice in a row.** It needs a memory between refreshes, for something that puts itself right.

## Consequences

- A refresh during `git pull`, a rebase or a sync can miss cards. Their items go and come back at the next refresh, with the history from the card. What only Lighthouse knows of such an item can be lost: one above the lowest level
  falls out of a Delivery it was picked for by hand, unless another unit still holds it.
- A folder that is gone or empty, for example because its drive is not connected, removes nothing: without its workflow file the refresh fails.
- Extra working copies, submodules and synced folders work without extra code. But a folder that holds several copies of the same cards has each workflow key twice, and both are refused, as today. Then the folder of one copy is chosen.
- A branch named in the `sources` of a workflow file is ignored.
