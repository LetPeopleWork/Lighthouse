# ADR-303: Lighthouse reads Kanban as Code cards from git through a library and keeps no copy by default

**Status**: Proposed (2026-12-24, Epic #6427, Story #6980)

## Context

Lighthouse gets a connector for work kept as markdown cards in a git repository. It must work with any git host, in the
container image (also with a read-only disk) and in Standalone on Windows, macOS and Linux, where the user may not have
git installed.

## Decision

1. Lighthouse fetches through **LibGit2Sharp**, over `https`. `http` is allowed only without a token. Every
   other form is refused before the library sees it: `ssh`, `git`, `file`, plain paths, and an address with a user name or
   password in it, which would be stored unencrypted. Addresses inside the company network are allowed on purpose, because
   that is where many git servers are.
   The library keeps the git part only. **Every byte goes through .NET's own HTTP client**, which the library supports as a
   transport of our own. Redirects are not followed, so the token has no second host to go to.
2. Each read fetches one branch into a new temporary folder without a checkout, reads the files from the commit, and
   deletes the folder. By default nothing is kept between reads.
3. Such a fetch stops after 60 seconds or 200 MB. For larger repositories a connection can **keep a local copy**: a cache
   in the data folder that is fetched again when it is missing or damaged, and is never the source of truth.
4. Card headers are read with **YamlDotNet**, with every value taken as text and a repeated key treated as an error.

## Evidence

A trial on 2026-12-24 with LibGit2Sharp 0.32.0 on .NET 11 read a 16-commit repository in about 0.5 seconds, on the machine
and in `aspnet:11.0` with a read-only disk. A private repository without a token and a missing one give the same answer.
**SHA-256 repositories cannot be read** (tried 2026-12-31): git has a second, newer format for its commit ids, and GitHub now offers it
for new repositories. LibGit2Sharp 0.32.0 answers "unknown object format 'sha256'". libgit2 itself reads it from version 2.0.0
(December 2026), so we expect it with a later LibGit2Sharp. Until then the connection check names this as the reason.
The `Depth` setting had no effect in the trial, so the full history is fetched. **Not tried yet:** the single-file
Standalone build, Windows, and macOS, and
tokens on GitHub, GitLab and Azure DevOps (git wants a user name next to a token, and hosts differ), redirects, and a server
that stops answering: the library's progress callback cannot stop a fetch that receives nothing.

**Second trial, 2026-12-31, on Linux**, against a git server on the same machine and against GitHub:

| Case | Result |
|---|---|
| Open repository, and a right token | fetched; our own card repository, with 1,265 cards and 20 MB of attachments, takes 0.4 seconds on the same machine |
| Wrong token | the library asks for the token a second time; refusing then ends the fetch |
| Redirect to another host with a token | the library asks again and names the new host; refusing sends no token there |
| No token, or a missing repository on GitHub | the same answer for both |
| More than the size limit, or a slow server past the time limit | the progress callback stops the fetch at once |
| **A server that accepts the connection and stays silent** | **cannot be stopped.** The fetch has to run on a thread of its own that is left behind at the limit |

**Third trial, 2026-12-31, on Linux**, with all traffic going through .NET's HTTP client:

| Case | Result |
|---|---|
| Open repository, right token, our public repository on GitHub | read |
| Server silent from the start, or in the middle of the download | stops at the limit |
| Redirect | not followed, nothing is sent to the new address |
| Wrong token, or none | one answer, 401 |
| More than the size limit | stops |
| SHA-256 repository | "unknown object format", as before |

This solves the silent server without a thread that is left behind. It also uses the machine's certificates and proxy settings
like the rest of Lighthouse. **Not tried yet:** Windows, macOS, the single-file Standalone build, and real tokens on GitHub,
GitLab, Bitbucket and Azure DevOps. The first three are tried through CI.

## Rejected

- **The library's own network code:** a server that goes silent holds its thread for as long as the process runs. A first request of
  our own and a thread that may be left behind would work around it. This is the way back if our transport fails on a platform.
- **The `git` program:** Standalone users may not have it, and the image would grow.
- **The API of each host:** one adapter per host, and one call per card on some of them.
- **A local copy for every connection:** faster, but it needs storage that survives, cleaning up, and care with several
  instances. The fetch is short enough without it.

## Consequences

- Two new packages. The native git library has a GPL license with an exception for linking; `NOTICE` must name it, and the
  license text is checked before the first release.
- About 22 MB of native files for all platforms, less when only the shipped platforms are packed.
- Large attachments in the card repository make every refresh slower, because git fetches them too.
