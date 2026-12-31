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
   The token is never sent to another host or over `http` after a redirect.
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
Standalone build, Windows, and macOS. The first slice starts with them. It also tries
tokens on GitHub, GitLab and Azure DevOps (git wants a user name next to a token, and hosts differ), redirects, and a server
that stops answering: the library's progress callback cannot stop a fetch that receives nothing.

## Rejected

- **The `git` program:** Standalone users may not have it, and the image would grow.
- **The API of each host:** one adapter per host, and one call per card on some of them.
- **A local copy for every connection:** faster, but it needs storage that survives, cleaning up, and care with several
  instances. The fetch is short enough without it.

## Consequences

- Two new packages. The native git library has a GPL license with an exception for linking; `NOTICE` must name it, and the
  license text is checked before the first release.
- About 22 MB of native files for all platforms, less when only the shipped platforms are packed.
- Large attachments in the card repository make every refresh slower, because git fetches them too.
