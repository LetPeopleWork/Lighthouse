# ADR-303: Lighthouse reads Kanban as Code cards from git with a reader of its own

**Status**: Accepted (decided 2026-12-24, revised and shipped on `main` 2027-01-01, Epic #6427, Story #6980)

## Context

Lighthouse gets a connector for work kept as markdown cards in a git repository. It must work with any git host, in the
container image (also with a read-only disk) and in Standalone on Windows, macOS and Linux, where the user may not have
git installed.

The first version used a git library, LibGit2Sharp. It works, but it always fetches every file with its whole history. Cards often share a repository
with code, pictures or PDFs, and then most of the time is spent on files nobody needs: 26 seconds and 192 MB for Lighthouse's own repository.
The library has no setting for less.

## Decision

1. Lighthouse reads with **a git reader of its own**, over .NET's HTTP client and git's protocol version 0. It asks for the newest commit, then for the file names
   without the files, then for the Markdown files only. No git library, and no `git` program.
2. `https` only; `http` is allowed without a token. Every other form is refused before the first request: `ssh`, `git`, `file`, plain paths, and an
   address with a user name or password in it, which would be stored unencrypted. Addresses inside the company network are allowed on purpose, because
   that is where many git servers are. Redirects are not followed, so the token has no second host to go to.
3. **Nothing of a repository is written to disk.** The last read of a commit is kept in memory for 10 minutes after its last use: path and header of each Markdown file, no texts and no other paths.
   Every read asks the server for the newest commit first, with its own token. A kept read is found by the address and the commit the server named, so nothing old is
   shown, and a connection without access gets nothing. Reads of one commit at the same moment with the same token share one download, so nobody is told a reason that belongs to somebody else's token.
4. A server that cannot leave files out, or does not hand out single files, sends the newest commit as a whole, or the whole branch. The limits are the same. When a server refuses the caller (401, 403, 404, 429), the read ends and nothing larger is asked for.
5. One read stops after 60 seconds for the question and 60 for the download, or when it needs more than 200 MB of memory by our count. Everything is counted before it is built, also every path with its full length. Two downloads run at once at the most, and
   kept reads take 50 MB together at the most.
6. Every object is found by the ID computed from its content. Both ID formats of git are read, SHA-1 and SHA-256.
7. Reading only. Writing to a repository needs a decision of its own.
8. Card headers are read with **YamlDotNet**, with every value taken as text and a repeated key treated as an error.

## Evidence

**Against public servers, 2027-01-01, Linux, without a token.** A throwaway program of about 200 lines:

| Repository | With the library | Own reader |
|---|---|---|
| Lighthouse on GitHub (14,726 files, 2,810 Markdown) | 26.0 s, 192 MB | 5.4 s, 18 MB |
| a small one on GitHub (38 files) | 0.6 to 0.7 s, 90 kB | 0.6 to 0.7 s, 18 kB |
| one each on GitLab, Codeberg, Bitbucket and Gitea (309 to 3,011 files) | not tried | 0.5 to 2.8 s |

Every file came back complete.

**Against the `git` program on the same machine, 2027-01-01:**

| Question | Result |
|---|---|
| A server with and without `filter`, in the SHA-1 and the SHA-256 format | the same files in all four cases |
| Where a compressed object ends | `ZLibDecoder` of .NET 11 says it exactly, in 20,000 made-up cases, and refuses a wrong checksum |
| Lighthouse's repository | 0.6 seconds without the network, 54 MB unpacked, at most 222 MB for the whole program |
| Headers of 1,269 made-up cards | read in 0.3 seconds, 10 MB kept |

**From the trials of the library, still true:** with all traffic in .NET's HTTP client, a server that goes silent is stopped at the limit, a redirect sends nothing to the new address, and a wrong token gets one
answer, 401. A private repository without a token and a missing one give the same answer.

**The own reader on GitHub and Azure DevOps, 2027-01-01:** one private repository with about 1,270 cards, kept on both hosts, and on each a token that may only read code. Both gave the same files, titles and states;
the first read took 7 to 12 seconds on GitHub and 3 on Azure DevOps, a read of what is kept under one second. Azure DevOps refuses a client that does not say `multi_ack`, so the reader says it to every server that offers it.
A missing and a wrong token give the same message on both.

**Not tried yet:** the own reader with a real token on GitLab and Bitbucket, and a real server without `filter`.

## Rejected

- **LibGit2Sharp**, as in the first version: it fetches everything. It also brings about 22 MB of native files for every platform, with a license that `NOTICE` has to name.
- **The `git` program:** Standalone users may not have it, and the image would grow.
- **The API of each host:** one adapter per host, and one call per card on some of them.
- **A copy on disk:** it needs storage that survives, cleaning up, and care with several instances, and it holds the customer's files unencrypted. With only the cards to download it gains little.
- **Keeping nothing at all:** several units often read the same repository, and each would download it again.
- **Asking only for the folders with cards:** one more round trip for everybody, and the reader would have to know what a workflow file is. It can be added later.

## Consequences

- About ten small classes of git's protocol are ours to maintain. The protocol version is old and stable; servers have to keep it for old clients. If one drops it, version 2 has to be added.
- One package with native files and its paragraph in `NOTICE` go away. YamlDotNet stays.
- Repositories in the SHA-256 format can be connected.
- A server without `filter` may send less than with the library: about 100 MB of files in the newest commit is the end.
- A cancelled refresh ends at once. A download that has begun goes on for 60 seconds at most, because others may wait for it.
- **Writing back** and **a repository in a folder** (Story #6983) get no help from a library. Our reader knows git's conversation, not how git stores a repository on disk, and it cannot write. Each of them decides
  again how it is done.
