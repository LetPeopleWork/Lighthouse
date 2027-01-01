# Feature Delta: epic-6427-kanban-as-code

**ADO**: Epic #6427 *Markdown Based Cards System for Lighthouse*.
**Waves**: DISCUSS (2026-12-24). DISCOVER, DIVERGE and a DISCUSS for the standard itself ran on 2026-11-25 in the
private organization repo. DISCOVER ended with "more evidence needed": there is no proof of demand yet, and this
Epic is a deliberate small bet that also produces a working demo.
**Size**: L. Three nwdes features (F1 to F3), delivered in order. F4, the switch away from ADO, is no longer part of this Epic (D35).

This repo is public. Do not write customer, partner or reporter names into this file.

## Where we stand (2027-01-01)

F1 (Story #6979), F2 (Story #6980) and F3 (Story #6981) are delivered and their Stories are closed. F4 has left this Epic (D35).
**F5 (Story #6983), the last Story, is built, examined and finalized since 2027-01-01** (`docs/evolution/story-6983-cards-in-a-folder/evolution.md`).
What is left of the Epic are the two lists "Not tried yet" and "To discuss at the end of the Epic".

## The request, unchanged

> epic 6427, the description is very rough. what we starteed in our organization repo as well as in the kanban-as-code
> repo (description also in https://kanban-as-code.letpeople.work/ ) is to think about how to "design" a kanban system
> that we're having fully in markdown within our version control.
>
> We started evaluating the standard, and have some ideas too on how to imrpvoe it. however, the next step we see is to
> move the lighthouse workitems off azure devops, adn then manage those things in our repo directly. we want to
> integrate this with the nwave feature concept (ideally) so slices = user stories and features = epics and maybe even
> have a third level (1..n features). so that when nwave moves things around, it is reflected in our workflows on the
> right level. that's step 1. step 2 would then be to make a first integration from lighthouse itself (connector) so we
> can read this. would be a question on whether we want to work against a remote git repo, github, gitlab, local files
> etc. but we need to see (that's probably a "minor" detail and we can pick one for an initial connector).
>
> The goal is to test the standard and proof it works, while also figuring out what needs improvement (e.g. we are
> considering extending the standard so we can write back and have a list of optional params that can be used so we
> could put forecasting details on it).

Added by the maintainer on the same day:

> we may even want to offer a "backfill" for people that want to move from ADO or Jira to this. should be simple enough
> and we could at least do an ADO version of it right now as part of this epic

> on the definition of value, I think we could add it already although it's not in the standard yet. [...] I think
> slices are not needed as part of the workflow, then let's do nwdes features (~= Stories) and epic (1..n nwdes
> features). we can also adjust claude.md (once done) to essentially rely on the kanban-as-code stuff. as part of this,
> we anyway wanted to build a "generic" skill we can distribute with the standard so it knows how it works. [...] we can
> here make some assumptions about what will end up in the standard, but I'd not push that back yet. first we try and
> demo here, then we potentially integrate. Bugs would be on the same level as stories in my mind.

## Outcome

- **Maintainer:** plans and tracks Lighthouse work as cards in git, and the board stays true while nWave works.
- **Lighthouse user who keeps work in git:** connects a repository and gets the same flow metrics and forecasts as with
  any other tracker.
- **Someone leaving ADO:** can use the same backfill for their own project. This Epic delivers and tries it for ADO only;
  Jira comes later.
- **The standard:** has been used for real work with two levels, and we have a list of what it lacks.

## Confirmed decisions (maintainer, 2026-12-24)

| # | Decision |
|---|---|
| D1 | nWave works on two levels: **Epic** (1..n nwdes features) and **Feature** (one nwdes feature, roughly a Story). Slices are not in the workflow. A third level above them: see D19. |
| D2 | Bugs are on the Feature level. |
| D3 | The cards live in a dedicated **private** repo. The Lighthouse repo is public, some items name customers or describe open security work, and a commit on `main` during EXAMINE invalidates its verdict. |
| D4 | Order: ADO backfill, connector, nWave moves the cards, switch away from ADO. ADO stays the source of truth until the switch. |
| D5 | Write-back is not in this Epic. It becomes its own later Epic. |
| D6 | The backfill covers every Epic, User Story and Bug except Removed ones, open and closed, with full state history. Tasks and Initiatives: see Q1 and Q2. |
| D7 | The connector reads **any git URL**, with an optional token. Narrowed by D29. |
| D8 | Backfilled cards keep their ADO number. Cards created **after the switch** continue the counter (highest number plus one). Until then only ADO gives out numbers. |
| D9 | Each workflow file carries a **definition of value** now, although spec v0.1 does not have it. |
| D10 | Nothing goes back into the public standard yet. We try it and demo it here first, and keep the list below. |
| D11 | A **generic skill**, distributable with the standard, explains how to work with it. Lighthouse's own rules stay in our workflow files. |
| D12 | `CLAUDE.md` is changed last. It then points to the skill and the workflow files, and drops the rules that moved there. |

| D13 | The states of the Feature and Epic workflows are the ADO **board columns**, not the ADO states. |
| D14 | Both definitions of value are right. The size limits (more than five slices is too big, one slice of a larger change is too small) are **guidelines**, not rules; a case may break them. |
| D15 | The backfill is **idempotent**. ADO and the cards run in parallel for a while, and the switch follows as soon as everything works. |
| D16 | The private card repo is `LetPeopleWork/lighthouse-backlog`, created by the maintainer (private and empty on 2026-12-24). |
| D17 | SLE: Feature 85 % within 2 days, Epic 85 % within 10 days. |
| D18 | WIP. Feature: at least 1 and at most 3 in the whole system (CONWIP). Epic, per column: at least 1 in Implementation and at most 1, plus one optional continuous-improvement item; at most 3 in Ready to Release; no other limit. Initiative: none. |
| D19 | **Initiative** is a third level above Epic, with the 4 existing items. It is there to test more than two levels. It has no WIP limit and no SLE, and nWave does not touch it. |
| D20 | An Epic is finished when it is Released. Released stays a state of its own, so that we can see whether feedback came. |
| D21 | An exception to a WIP limit is written as a sentence in an optional `rule`, not as a filter such as `without_label`. |
| D22 | Tasks are ignored, like Removed items. |
| D23 | A checker says whether cards and workflow files are valid. It also runs as CI in `lighthouse-backlog`. |
| D24 | The backfill keeps the comments of an item, at the end of its card. |
| D25 | The backfill downloads images and attachments and links them from the card. |
| D26 | The connector is free and is called "Kanban as Code (git Repo)". |
| D27 | Large repositories must work: keeping a local copy becomes an option of the connection. Changed by D47: every connection keeps one. |
| D28 | Breaking work down is a skill of its own. |
| D29 | The first version reads `https` addresses, and `http` without a token. SSH is not planned, but the design leaves room for it. |
| D30 | How a repository is reached is a choice in the connection form, and each choice shows its own fields. The folder on this computer is one of them (Story #6983). |
| D31 | The keys follow the flight levels: `LH1` Features and bugs, `LH2` Epics, `LH3` Initiatives. |
| D32 | The checker also runs as a pre-commit hook in `lighthouse-backlog`, and a skill lets agents check cards and repair them. |
| D33 | (2026-12-28) Kanban as Code stays **hidden in Lighthouse** until v1 of the standard is settled: we test and extend it internally first. A server setting, `Preview__KanbanAsCode`, switches it on. It is off in every published build, `dev-latest` included, and on in a local development run. Our own instances set it in their docker command. No docs, screenshots, release notes, website line or usage-data event until then. |
| D34 | (2026-12-28) F1 will be delivered with the `standard` rigor profile for all five slices. Its tools stay in the public `kanban-as-code` repo. Work there happens on `main`, as in Lighthouse, without a branch. |
| D35 | (2026-12-31) The switch away from ADO (F4, Story #6982) is **not part of this Epic**. The Story has no parent now. The maintainer starts it later, once they are happy with F1 to F3. Until then ADO stays the source of truth. |
| D36 | (2026-12-31) A re-run of the backfill never loses what did not come from ADO. ADO wins for the fields it supplies. Fields a person added to a card stay, and cards created by hand are never touched. What a stopped run left behind is set aside, not thrown away. A card is deleted only if it came from ADO and its item is Removed there. This replaces A12 and the part of SP1 and SP3 that says otherwise. |
| D37 | (2026-12-31) The tools in `kanban-as-code` start as a **proof of concept**: they must work, but they will change, so they are written directly, without nwdes, oracles, reviews and EXAMINE. This replaces the profile of D34 for F1. What we build **in Lighthouse** (F2 and Story #6983) stays production ready and takes the full route. |
| D38 | (2026-12-31) F3 (Story #6981) first keeps **both** up to date, ADO and the cards, because we use both for some time. ADO stays the driver. With the switch (Story #6982) this changes to `lighthouse-backlog` only. This replaces the trial workflow of Q5. |
| D39 | (2026-12-31, proposed) Attachments above 5 MB can stay in ADO and are only linked; the mapping lists them. Five files of two items are left there, which brings the attachments from 94 MB to about 20 MB. |
| D40 | (2026-12-31) `lighthouse-backlog` was first created in git's SHA-256 format, which the git library cannot read. It was replaced by a repository in the SHA-1 format; the first one is deleted. The message for such a repository is tested with a throwaway repository on the test machine. |
| D41 | (2026-12-31) The sketches of the F2 connection form and the workflow picker are confirmed as they are in the F2 design. |
| D42 | (2026-12-31) The git library is tried **on Linux only** before F2-S1. The maintainer tries Windows and macOS later through CI. This narrows the F2 design, which wanted all three first. |
| D43 | (2026-12-31) F2-S1 runs in AFK mode with the `thorough` profile (opus / sonnet), mutation testing for the slice, and a push. It holds after this slice. |
| D44 | (2026-12-31) `kanban-as-code` never names Lighthouse: not in tools, skills, examples or documents. Lighthouse and `lighthouse-backlog` may name `kanban-as-code`. The two mentions on its website (`site/index.html`) stay for now. |
| D45 | (2026-12-31) A card that went back to to-do and was started again counts as started at its **last** start, as Lighthouse does it for every tracker. The standard counts from the first start. |
| D46 | (2026-12-31) An item whose card moves to a state the unit does not list is **removed from the unit**, as for every other tracker. It comes back with its history when the state is listed. P3 of Story #6980 is reworded for this. |
| D47 | (2026-12-31) **Every connection to a card repository keeps a local copy.** The first read downloads the repository, and choosing a workflow file and every refresh then fetch only what is new. All levels share the copy. A missing or damaged copy is downloaded again, and it goes with the connection or when the address or branch changes. The checkbox "Keep a local copy" of the confirmed sketch goes away. F2-S5 delivers this and is built right after F2-S1, before F2-S2. This replaces the option of D27 and changes D41 and ADR-303. |
| D48 | (2026-12-31) **A repository in a folder (Story #6983) is not for Standalone only.** It also works in Docker with a mounted folder and on a server, for example with a network drive. The details are discussed when the Story starts. Proposal: in Standalone every folder works, on a server only folders the operator allows in a setting. To settle as well: who keeps the folder up to date, and folders that belong to another user in Docker. |
| D49 | (2027-01-01) **With https, nothing of a repository is ever written to disk, and the last read stays in memory for a short time**, 10 minutes after its last use, because several units often read the same repository. Every read first asks the server for the newest commit, with the connection's own token, and uses what is kept only if nothing changed. Kept are only the path and the header of each Markdown file, never the text below a header. This replaces the local copy of D27 and D47. |
| D50 | (2027-01-01) **Lighthouse reads git with a reader of its own.** It asks for the newest commit, then for the file list, then only for the Markdown files. LibGit2Sharp goes away, and the `git` program is not needed. F2-S5 delivers this and is still built right after F2-S1. Writing to a repository (D5) is not part of it: it is a later problem with a decision of its own. |
| D51 | (2027-01-01) Messages that change with F2-S5, all confirmed: repositories in git's SHA-256 format are read, so their refusal goes away (this changes D40); "Reading the repository needs more than 200 MB, so Lighthouse stopped. ..." replaces the sentence about a repository larger than 200 MB; the message about a temporary folder goes away; a server that gets too many requests is named with its error 429 and "Try again later."; a typed path that does not end in `.md` is always "not a workflow file". F2-S5 changes no screen. |
| D52 | (2027-01-01) `kanban-as-code` names **neither Lighthouse nor nWave** (extends D44). What belongs to nWave or to our board lives in the Lighthouse repository. |
| D53 | (2027-01-01) **There is no `card` command.** An agent edits the card with the steps of the skill `kanban-as-code`, and the checker finds mistakes. This replaces DF1 and the command in the F3 design. |
| D54 | (2027-01-01) `/ado-sync` is now called **`/board-sync`**. It changes the item in ADO first and then brings the card up to date with the backfill for that one item (D38). Older documents keep the old name. |
| D55 | (2027-01-01) Keeping a repository locally is never an option of the https connection (adds to D48 and D49). Whoever wants it local uses a folder, Story #6983. |
| D56 | (2027-01-01) **DISCUSS stays the place where an Epic is broken down** into Features, and nWave's design where a Feature is cut into slices. `/board-sync` holds each slice against the definition of value before it proposes a Story. The skill `break-down-work` is for teams without nWave, and for a quick look at an idea before DISCUSS. The skill `kanban-as-code` is linked, not copied. |
| D57 | (2027-01-01) F2-S2 works on **every level**, not only on the second one. Its oracle has three levels with a parent across each. F2-S3 and F2-S4 are built one after the other and share one refactoring, review, mutation run and push, because both are small. |
| D58 | (2027-01-01) No 5-minute review window after a slice, for every Story of this Epic. The summary is still posted, and the work goes straight on. |
| D59 | (2027-01-01, decided in AFK mode) The list of writers into another context's table gets the row "CardItem -> WorkItem" next to "CardItem -> Feature". `CardItem` now builds the item of a unit on any level. It writes to no table, and the other trackers that read several levels have the same two rows. |
| D60 | (2027-01-01) The *Closed Items Cutoff* of a unit does not limit which cards are read, as with Linear, CSV and ServiceNow. It stays like this, and no item is made for it. |
| D61 | (2027-01-01, changed the same evening) **F5 reads only allowed folders, in every kind of installation, Standalone included. A System Admin sets them in the app, and they are stored in the database.** It is not a setting of the server: a Standalone user could hardly set one. In a company Lighthouse mostly runs in Docker, where it reaches only mounted folders anyway, and otherwise the list stays empty. This replaces the proposal in D48. |
| D62 | (2027-01-01) The user keeps the folder up to date. Lighthouse only reads it. This holds for now: writing back (D5) may change it later. |
| D63 | Replaced by D74: there is no branch. |
| D64 | Replaced by D74. |
| D65 | Replaced by D74: every layout works. |
| D66 | (2027-01-01, proposed) A folder of another user is no problem as long as Lighthouse may read it. This settles the last open point of D48. |
| D67 | (2027-01-01) "Folder" is always offered in the connection form. While no folder is allowed, the message leads to the place where a System Admin allows one, as a link. This answers Q20. |
| D68 | (2027-01-01) Lighthouse does not say how old a folder is. Users take care of updates. This answers Q21. Since D74 there is no commit to name. |
| D69 | (2027-01-01) The allowed folders are a list, entered as full paths, without a folder browser. Each entry allows that folder and everything below it. Saving a new entry checks that the folder exists and can be read. |
| D70 | (2027-01-01) In the connection, the user picks one of the allowed folders and may add the rest of the path, for example `/storage/repos` and `lighthouse-backlog`. The check of the connection makes sure that the folder and a workflow file are there. |
| D71 | (2027-01-01) It stays one connector. Only the reading differs; the card handling is exactly the same. |
| D72 | (2027-01-01) Only new entries of the allowed folders are checked when the list is saved, so a drive that is offline does not block other changes. Removing a folder that a connection uses is possible without a warning: its next refresh fails with a message, and its last data stays. While no folder is allowed, the choice in the connection is empty and a link leads to the setting (refines D67). |
| D73 | Replaced by D75. |
| D74 | (2027-01-01) **A folder is read as plain files, without git (ADR-309).** Any folder works, changes count before they are committed, and the connection has no branch. This replaces "the last commit, not unsaved work" in the Story. |
| D75 | (2027-01-01, proposed) F5 is one slice again, because the forms of a git repository on disk no longer matter. |
| D76 | (2027-01-01) Items that go and come back, because files were missing for a moment, are accepted. Lighthouse does nothing about it: what happens in the folder is the user's business. |
| D77 | (2027-01-01) DELIVER of F5 runs in AFK mode: profile `thorough`, one slice, mutation testing at the end, a push to `main` when all checks are green, and CI is watched. The messages of the design are confirmed. |
| D78 | (2027-01-01) The sketches of F5 (the list of allowed folders, and the two fields of the connection) are confirmed as in the design. The tracker is called **"Kanban as Code (Folder or git)"** (changes D26, answers Q22). |
| D79 | (2027-01-01) F5 is also checked in Docker before the push, with an image built from the finished code: a card folder mounted read-only, from the set-up to a refresh; a folder the container's user may not read; and a path that exists only outside the container. Each must work or give its message. **Done 2027-01-01** with the image of `b050d3784`, user 1654, no git inside: each of them worked or gave its message, a new file on the host was there after the next refresh, a right taken away failed the refresh and kept the items, and no file changed. |

## Not tried yet, to try at the end of the Epic

The maintainer creates throwaway repositories on Azure DevOps, GitHub and GitLab for this. Add a line whenever something is left untried.

| What | Why it can differ |
|---|---|
| A token on GitHub, GitLab and Azure DevOps | the user name git wants next to a token differs per host |
| A real redirect, for example a renamed repository, and a GitLab address without `.git` | hosts redirect in different ways |
| A repository in the SHA-256 format on GitHub | so far only tried with a local one |
| Windows, through CI | native library |
| macOS, through CI | the native library must be signed |
| The single-file Standalone build on all three systems | the native library must be found inside the one file |
| The container image with a read-only disk, with the final code | the trial used a small program |
| F5: a network drive, Windows, Standalone on all three systems (Docker is done, see D79) | slow or hanging drives, links and rights on Windows, and macOS asking for permission |

Carried over from today's rules: **only the maintainer moves an Epic.** Nothing in this Epic changes that.

## To discuss at the end of the Epic

- **Types as a filter (goes with A13).** The maintainer can imagine a unit that shows only the bugs of a workflow file, and another level that
  reads the same file and shows only its stories. In F2 a unit reads all cards of its file. To settle: does the workflow file have to list its
  types, or may it; and what does a unit without a choice show? Proposal: all cards. That needs a new
  rule: in the connection mapping a tracker either has no item types (Linear, and this one in F2) or needs at least one per level. With types,
  cards without a type need a name to choose, such as `Card`, and units that exist by then need their level filled in once.

- **Switching trackers off (an idea of the maintainer, 2027-01-01, not for F5).** A company that only uses Jira does not need Azure DevOps, Linear or Kanban as Code in the
  list. A System Admin could switch trackers off in the app, as Azure DevOps does it with its features.

## Tried by the maintainer (2026-12-31)

The maintainer connected `lighthouse-backlog` in the app, picked a workflow file and set up a unit. It works as wanted. Moving a card and
refreshing was not tried.

**Choosing a workflow is slow; a local copy for every connection solves it (D47).** Measured on that connection: listing the workflow files took
30.6 seconds once and 7.4 seconds right after, and reading the chosen file 8.7 seconds. Each of the two steps, like every refresh, fetches the
whole history of the branch again and throws it away, and this repository holds about 1,400 files. The very first download stays as long as it
is; whether it can be made smaller by fetching only the newest commit is looked at in the same slice (the library's `Depth` setting had no
effect in the first trial, ADR-303).

**What the copy holds is open, because of repositories with code in them.** The maintainer (2026-12-31): a copy of a monorepo keeps lots of data
that nobody needs here. F2-S5 therefore starts with a trial on GitHub, GitLab and Azure DevOps, with sizes and times of a small and a large
repository, before its design is settled:

- the file list first and then only the cards (git's "partial clone"); to find out: which hosts offer it, and how to do it, since LibGit2Sharp
  probably cannot;
- only the newest version of all files ("shallow") where the first does not work;
- a size limit with a clear message for what is still too large.

Reading files over each host's own HTTP interface keeps the least, but needs one implementation per host and leaves other git servers out
(against D7). Already possible today and worth recommending for a monorepo: cards on a branch that shares no history with the code.

### The download trial (2026-12-31)

Measured with the `git` command (2.98), one run each, a bare copy of one branch. `lighthouse-backlog` on all three hosts, over https for GitHub
and ssh for the other two. The large repository is `Lighthouse` itself, on GitHub only.

| What is downloaded | GitHub | GitLab | Azure DevOps | Large repository |
|---|---|---|---|---|
| Everything, with history | 2.8 s, 20 MB | 5.5 s, 20 MB | 4.4 s, 20 MB | 18.2 s, 190 MB |
| All files, newest commit only | 3.0 s, 20 MB | 4.5 s, 20 MB | 4.0 s, 20 MB | 15.4 s, 80 MB |
| File list only, newest commit | 1.2 s, 0.15 MB | 2.0 s, 0.15 MB | 1.9 s, 0.15 MB | 0.8 s, 0.8 MB |
| then all 1,269 Markdown files | 1.4 s, 1.1 MB in total | 2.4 s, 1.1 MB in total | 2.0 s, 1.1 MB in total | not tried |
| Asking only "is there anything new?" | 1.0 s | 1.8 s | 1.7 s | not tried |

- **All three hosts send the file list without the files**, Azure DevOps too.
- **The history is not what makes our repository slow**, against what was assumed above: it has five commits. The 20 MB are pictures, a video and
  PDFs next to the cards; the cards are about 2 MB unpacked. So "newest commit only" gains nothing here, and it is not the way out for a monorepo
  either (80 MB).
- **File list first, then only the cards, solves both cases.** The copy stays small whatever else is in the repository.
- Not tried: a self-hosted server that does not offer it, https with a token on GitLab and Azure DevOps, a refresh after a real change.
- Open for the design: LibGit2Sharp 0.32 has no setting for it, so it means running the `git` program (is it there in the
  Docker image? today it is not; and on Windows, in Standalone?) or own code for this one request. The maintainer decides.
- The times in the app (7 to 31 s) are longer than any row here. Where the rest goes is not measured yet; do that first.

### Where the app's seconds go, and a reader of our own (2027-01-01)

Measured from Linux against public repositories over https, without a token. "App today" is the reader of F2-S1 (LibGit2Sharp). "Own reader" is a
throwaway program of about 200 lines: it asks for the newest commit, then for the file list without the files, then for the Markdown files only.
It uses no git library and no `git` program.

| Repository | App today | Own reader |
|---|---|---|
| `kanban-as-code` on GitHub (38 files) | 0.6 to 0.7 s, 90 kB | 0.6 to 0.7 s, 18 kB |
| `Lighthouse` on GitHub (14,726 files, 2,810 of them Markdown) | 26.0 s, 192 MB | 5.4 s, 18 MB |
| a GitLab repository (2,158 files) | not tried | 1.1 s |
| a Codeberg (Forgejo) repository (309 files) | not tried | 0.5 s |
| a Bitbucket repository (1,961 files) | not tried | 1.3 s |
| a Gitea repository (3,011 files, 2,650 of them Markdown) | not tried | 2.8 s |

- **The app downloads everything, and that is the time.** Of the 26 seconds, about 12 are spent waiting for the network. Most of the rest passes
  while the library works through the 192 MB it receives. Our own part, reading the files from the commit, takes 0.6 seconds.
- **Every file came back complete** on all five hosts; each one is checked against its id.
- All five hosts say that they offer the file list without the files. Azure DevOps says so too, over ssh.
- "Is there anything new?" is one request and took 0.2 to 1.1 seconds.
- Not tried: the own reader against Azure DevOps, with a token, or against a server that does not offer the file list alone. The 7 to 31 seconds of
  `lighthouse-backlog` were not measured again, because it is private and the trial used no credentials.

## What the backfill has to handle (counted 2026-12-24)

| Type | Cards | Open | Notes |
|---|---|---|---|
| Epic | 123 | 24 | 74 Removed ones left out |
| User Story | 943 | 25 | 224 have no parent; 150 Removed left out |
| Bug | 166 | 0 | 145 have no parent; 8 Removed left out |
| **Total** | **1,232** | 49 | |
| Task | 16 | 0 | not exported (D22) |
| Initiatives | 4 | 3 | above 9 Epics; exported as the third level (D19), so they come on top of the total |

"Open" means any state other than Closed, so it includes the 3 Released Epics.

## Proposed workflow files (for the maintainer to correct)

The spec wants one key per workflow, so each level has its own prefix, and each needs its own cards folder. "Entered when"
is the policy of the state. Each file also states its WIP rule (D18) and its SLE (D17).

### Feature workflow, key `LH1` (for example `LH1-6870`)

| State | Category | Entered when | ADO state |
|---|---|---|---|
| Backlog | todo | the card is written | New |
| Next | todo | it is planned as one of the next items | Next |
| Implementation | doing | work on its nwdes feature starts | Active |
| Verification | doing | it is pushed to `main` | Resolved |
| Done | done | CI is green on `main` | Closed |

**Definition of value.** A Feature is one change that a user, or the maintainer for internal work, can see and judge on
its own. A bug fix is a Feature-level item with `type: bug`.
**Usually not a Feature (guideline):** a technical layer without a result anyone can observe; something that needs more than five nwdes
slices (split it); one slice of a larger change (it stays inside nwdes).

### Epic workflow, key `LH2` (for example `LH2-6427`)

These follow the ADO board columns (D13, D20):

| State | Category | Entered when |
|---|---|---|
| Ideas | todo | the idea is written down |
| Options | todo | it is worth considering |
| Research | todo | the maintainer looks into it before committing |
| Planned | todo | the maintainer intends to do it |
| Implementation | doing | the maintainer starts it |
| Documentation | doing | the code is done, docs are being finished |
| Ready to Release | doing | everything is merged and waits for a release |
| Released | done | it is shipped, feedback is still open |
| Done | done | the feedback pass is over |

**Definition of value.** An Epic is one or more Features that together give some users something valuable, and it can be
released even if no other Epic ever ships.
**Not an Epic:** a theme or a technical area that never finishes; a group of Features whose value only appears together
with another Epic (then they are one Epic).

### Initiative workflow, key `LH3`

States New, Active and Closed. **Definition of value (proposal).** An outcome we want for our users that takes several
Epics to reach.

### WIP limits as data (proposal, beyond the spec)

Each file states its WIP rule in words, as the spec requires, and also as an optional `wip` field that a tool can check:

```yaml
# Feature
wip:
  - { states: [implementation, verification], min: 1, max: 3 }

# Epic
wip:
  - { states: [implementation], min: 1, max: 2, rule: "One Epic, plus one optional continuous-improvement Epic" }
  - { states: [ready_to_release], max: 3 }
```

A limit counts the cards in its states together, so one shape covers a system limit and a column limit. A tool checks
`min` and `max` and shows `rule` as text. Whether the rule is kept is for people and agents to judge, so a tool would not
notice two ordinary Epics in Implementation.

Old column names are renames and map to today's states, so no retired state is needed (see the F1 design).

## Measured in ADO (2026-12-24)

Whole calendar days from Activated to Closed, first day included. ADO moves the Activated date when an item is started
again, so reopened items look shorter than they were. F1's full history will give the exact values.

| Closed in the last 180 days | Items | 50 % | 85 % | 95 % | Longest |
|---|---|---|---|---|---|
| Feature level (Stories and Bugs) | 457 | 1 | 2 | 3 | 10 |
| Epic | 39 | 13 | 26 | 77 | 79 |

| In progress, last 90 days | Average | 85 % of days at or below | Highest | Now |
|---|---|---|---|---|
| Feature level | 1.5 | 3 | 4 | 3 |
| Epic (Active and Released) | 4.6 | 6 | 7 | 5 |

How long Epics took, for 34 closed in the last 180 days. The other 5 have more than 200 changes in ADO, which arrive in
several pages and were not read here; the backfill must read all pages.

| Measured from Active to | 50 % | 85 % | Within 10 days |
|---|---|---|---|
| Released (or Resolved, if it was never Released) | 8 days | 19 days | 62 % |
| Closed | 13 days | 27 days | 38 % |

## What each ADO field becomes (proposal)

| ADO | Card |
|---|---|
| Id, title, description | `id` with the prefix, `title`, body as markdown |
| Board column and its changes | `status` and `transitions`, with who and when. Old items without a column use their ADO state |
| Type Bug | `type: bug` |
| Parent | `parent`, only if the parent is exported too |
| Backlog order | `order` |
| Predecessor links | `dependencies` |
| Assigned to | `assignee` |
| Tags | `labels` |
| Reported by | an extra field, because release notes credit the reporter |
| Link to the item | `url` |

ADO has no single "blocked" field. The tag `Blocked` is the only mark in use, on one item, and becomes `blocked: true`.

## Features and slices

Each feature is its own nwdes feature with its own oracle, review and EXAMINE.

### F1. ADO backfill (Story #6979)

*A maintainer turns an ADO project into Kanban as Code cards, with their history, as often as needed.*

| Slice | What can be observed | Size |
|---|---|---|
| F1-S1 (walking skeleton) | One Epic with its Initiative, Features and bugs is exported from the real ADO project into the private repo. The existing local board (`kanban-as-code-ui`) shows it with the right states and dates. | M |
| F1-S2 | The checker names what is wrong with a broken card or workflow file. A commit in `lighthouse-backlog` is refused for it, CI fails for it, and an agent can repair it with the skill. | M |
| F1-S3 | Every Epic, User Story, Bug and Initiative that is not Removed at that moment is exported (1,236 on 2026-12-24), with a report of what was left out. | M |
| F1-S4 | The backfill can run any number of times while ADO is still in use. Each run brings the cards in line with ADO: new items are added, changed ones updated, removed ones deleted, and none is duplicated. If nothing changed, not one byte changes and there is no commit. | S |
| F1-S5 | Cards show the comments, images and attachments of their ADO item, without a link that needs ADO. | M |

DESIGN: `f1-ado-backfill/design.md`.

### F2. Lighthouse reads Kanban as Code (Story #6980)

DESIGN: `f2-git-connector/design.md` and ADR-303.

*A Lighthouse user connects a git repository and sees flow metrics and forecasts from its cards.* Depends on F1 for real data.

| Slice | What can be observed | Size |
|---|---|---|
| F2-S1 (walking skeleton) | The user adds a connection with a git URL and an optional token, picks a workflow, and a unit on the lowest level shows its cards with cycle time, throughput, age and WIP. | L |
| F2-S2 | A unit on any level above the lowest shows its cards, for example Epics, linked to the level below through `parent`, with forecasts. | M |
| F2-S3 | The user sees which cards could not be read, and why. | S |
| F2-S4 | For the same items, Lighthouse shows the same numbers from ADO and from the files. Each difference is explained. | M |
| F2-S5 | A repository is downloaded once per connection, and choosing a workflow file and later refreshes fetch only what is new (D47). **Built right after F2-S1.** | M |

Later, as its own Story #6983: Lighthouse reads a repository in a folder it can reach (D48).

### F3. nWave moves the cards (Story #6981)

DESIGN: `f3-nwave-moves-cards/design.md`.

*The board stays true while nWave works, without anyone maintaining it by hand.* Depends on F1.

| Slice | What can be observed | Size |
|---|---|---|
| F3-S1 (walking skeleton) | With the generic skill, an agent creates a card and moves it. The card is valid and pushed. This is shown on a sample board that has nothing to do with Lighthouse. | M |
| F3-S2 | Starting a Story moves its card to Implementation, pushing moves it to Verification, and green CI moves it to Done, each time after the move in ADO (D54). | M |
| F3-S3 | An agent asked to break an Epic down reads the definition of value and proposes Features that fit it. | S |

Until F4, ADO is the driver and nWave keeps both up to date (D38). The next backfill brings a card back in line with ADO, so
a move that only one of the two got is repaired and not lost.

### F4. Switch away from ADO (Story #6982, not in this Epic, D35)

Outline: `f4-switch/design.md`.

*Lighthouse work is planned and tracked only in the card repo.* Depends on F1 to F3.

| Slice | What can be observed | Size |
|---|---|---|
| F4-S1 (walking skeleton) | Daily work, from picking a card to closing it, runs on cards, AFK mode included. | M |
| F4-S2 | Release notes are drafted from the cards, with labels and reporter credits. | S |
| F4-S3 | The improvement board is built from the cards. | S |
| F4-S4 | After a last backfill, ADO is read-only and `CLAUDE.md` points to the skill and the workflow files. | S |

F4-S1 to S3 are built and tried against exported cards. The real switch happens in F4-S4, in one go, so that ADO and the
cards are never both the source of truth.

Files that use ADO today: `.claude/commands/` `board-sync.md`, `afk.md`, `continuous-improvement.md` and
`release-notes.md`; the skills `feature-checklists` and `sleepy-time`; and `CLAUDE.md`. `release.md` and the skill
`guided-review` also need a check, because they lead to ADO items.

### F5. Cards in a folder (Story #6983)

DESIGN: `f5-repository-in-a-folder/design.md` and ADR-309.

*A Lighthouse user whose cards are in a folder Lighthouse can reach gets the same metrics and forecasts without a git host.* Depends on F2. Size M, one nwdes feature with one slice.

The request is the text of Story #6983, changed by D61 and D74. What it promises:

| # | Promise |
|---|---|
| F5-P1 | The connection accepts a folder instead of a URL, without a token and without a branch. |
| F5-P2 | The cards are shown as they are in the folder, also when they are not committed or there is no git at all. |
| F5-P3 | A System Admin allows folders in the app and picks one of them in the connection, with a path inside it if needed. |
| F5-P4 | A folder that is missing, not readable or not allowed is named as the problem, when it is entered and at a refresh. The last good data stays. |
| F5-P5 | It works in Standalone, in Docker with a mounted folder, and on a server. |

| Slice | What can be observed | Size |
|---|---|---|
| F5-S1 (walking skeleton) | A System Admin allows a folder and connects it, and a unit shows its cards. Every reason why a folder cannot be read is named. | M |

Sad paths found while exploring, **proposed**: a file that is a link or cannot be opened (its item stays); a folder below that cannot be listed (the refresh fails); a drive that is gone or hangs; an allowed folder that is removed while a connection uses it.
A model was not explored: a read keeps no state, see the design.

## Journey

1. The maintainer runs the backfill. Cards appear in the private repo. If ADO refuses access, nothing is written and the
   maintainer signs in and runs it again.
2. They connect Lighthouse to that repo. If the repo cannot be reached, the connection check says why and they correct
   the URL or the token.
3. They compare the numbers with ADO. If they differ, they fix the backfill or the connector and compare again.
4. They let nWave move the cards.
5. Later, outside this Epic (D35), they run the backfill a last time, and stop using ADO.

Emotion: not supplied.

## Suggestions: sad paths found while exploring (not yet promised)

| # | Feature | Situation | Proposed outcome |
|---|---|---|---|
| SP1 | F1 | A card was edited by hand before the switch | The next run restores the card from ADO, history included, and the report says so |
| SP2 | F1 | An item is set to Removed after it was exported | Its card is deleted, and the report says so |
| SP3 | F1 | The run stops halfway | Nothing is committed; the next run starts clean |
| SP4 | F2 | The repo cannot be reached during a refresh | The last good data stays, and the refresh is shown as failed |
| SP5 | F2 | A card is invalid, for example its status and history disagree | It is named and keeps its last good data; the other cards are read |
| SP6 | F2 | A `parent` points to a card that does not exist | The card is shown without a parent |
| SP7 | F3 | Two writers move the same card | The second push is refused; the skill reads the new state and tries again |
| SP9 | F3 | Two writers take the same new number | The card file is named by its ID only, so git reports a conflict; the second writer takes the next number |
| SP10 | F3 | CI is red after the push | The card stays in Verification |
| SP11 | F1 | The parent is Removed in ADO | The card has no `parent`, and the report names it |
| SP12 | F1 | An item changed its type, so its history has states of the other level | Its old columns are read with the mapping of the level it is on now |
| SP13 | F1 | The history has a column the mapping does not know | The run stops, writes nothing and names the column |
| SP14 | F2 | The repo has no workflow file, or the file is invalid | The connection check says which file and what is missing |
| SP8 | F3 | The card repo cannot be reached while nWave works | The work goes on, and the missed move is reported |

**Exploration with Quint:** not run in this wave. F1 has one writer and one rule (ADO wins). For F2, reading is one-way.
F3 has real races (SP7); a model of moves and refused writes already exists in the board UI repo, so F3's DESIGN
should start from that model.

## Assumptions beyond spec v0.1

This is the list we may later bring back to the standard (D10).

A1 is confirmed (D9). The others are proposals.

| # | What we propose | What v0.1 says |
|---|---|---|
| A1 | The workflow body has a "Definition of value" section, with an optional "what it is not" | Nothing |
| A2 | Items that went straight to done use Lighthouse's existing rule: they start and close at the same moment, when they were done | Built that way in F2-S1 |
| A3 | Cycle time counts whole calendar days including the first, as Lighthouse does | Open question |
| A4 | Two moves with the same time are valid | "In time order", without saying if equal is allowed |
| A5 | A discarded card is deleted; git keeps it | Open question |
| A6 | Reported-by and tags from ADO are kept as an extra field and as `labels` | Extra fields allowed, none named |

| A7 | An item is finished when it first enters any `done` state and stays in one. Moving on from Released to Done keeps the finish date | The last entry into a done state counts, so Done would move the finish date |
| A8 | The optional `wip` field described above. Direction of the maintainer (2026-12-31, open): some predefined ways to control WIP, and `custom` with a text | WIP control is free text only |
| A9 | The Initiative workflow has no `sle` | A workflow without `sle` is invalid |
| A10 | A workflow file is every `workflow.md` whose header has `key` and `states` | The standard leaves open how a tool finds them |
| A11 | Candidate for a change: several workflows may share one key, as long as an ID is unique among them | The key must be unique for each workflow |
| A12 | Until the switch the backfill writes the whole card, so a field added by hand and a corrected history do not survive a run | Tools keep fields they do not know, and entries are only added |
| A13 | (2026-12-31, the maintainer is for it; an open question in the standard since then, not part of F2) A workflow file may list its item types next to its states, for example Story and Bug. A checker could then catch a misspelled type, and Lighthouse could offer a filter by type | A card has an optional, free `type`; the workflow file says nothing about types |

**On A11.** The key does two jobs today: it keeps IDs apart, and it tells which workflow a card is in. The folder already says
the second. With a shared key, a card that moves to another level keeps its ID, and links to it stay right (2 of our 1,236
items changed their type); one counter and one prefix would do. The price: a tool has to look through all workflows with
that key to find a card, and "unique" must be checked across them. We use three keys and see how it feels. The finding goes
to the standard later (D10).

Known gap that we do not solve here: the standard says whether a card is blocked, but not since when.

## Open questions

| # | Question | Proposal | Owner | Needed by |
|---|---|---|---|---|
| Q1 | Answered: see D19. | | | |
| Q2 | Answered: see D22. | | | |
| Q3 | Answered: see D18. | | | |
| Q4 | Answered: see D17. | | | |
| Q5 | Answered: see D38. | | | |
| Q6 | Answered: see D13. | | | |
| Q12 | Answered: see D20. | | | |
| Q7 | Answered: the backfill tool lives in the public `kanban-as-code` repo under `tools/`, with nothing Lighthouse-specific in it. It is a tool, not a change to the standard, so D10 still holds. Our mapping and the cards live in `lighthouse-backlog`. | | | |
| Q8 | Answered: see D26. | | | |
| Q9 | Answered: see D16. | | | |
| Q10 | Where does the generic skill live? | In `kanban-as-code/skills/`, which exists for this | Maintainer | F3-S1 |
| Q13 | Answered: see D28. | | | |
| Q11 | Who moves the card when CI turns green: the agent session, or a CI job with access to the card repo? | The session, as today; a CI job would need a token to the private repo inside a public one | Maintainer | F3 DESIGN |
| Q20 | Answered: see D67. | | | |
| Q21 | Answered: see D68. | | | |
| Q22 | Answered: see D78. | | | |

## DISCUSS checklist

| Item | Answer |
|---|---|
| RBAC impact | F2 adds a connection type to the existing connection page and uses its existing permissions. No new role or scope. F1, F3, F4: N/A, because they do not touch the app. |
| Lighthouse-Clients CLI / MCP | N/A, because the maintainer decided on 2026-12-22 to ignore client compatibility until the clients are reworked. |
| Website marketing surface | F2 is worth a line once released, and the Kanban as Code site lists a Lighthouse integration as planned. Not before v1 of the standard (D33). |
| Context map | F2 touches **Tracker integration**, and Work Items for one new kind of refresh finding, as a new driven adapter behind the connector port. New terms there: *card*, translated to a Work Item or a Feature at the boundary, and *workflow file*, which supplies the states. No new domain events. UI surface: the existing connection page. Update ADR-270 with F2. F1, F3, F4: N/A, because they are outside the app. |

**F5 (2027-01-01):**

| Item | Answer |
|---|---|
| RBAC impact | No new role or scope. System Admins create connections, as today. The list of allowed folders is for System Admins too, as the connections are (D61). |
| Lighthouse-Clients CLI / MCP | N/A, because the clients are being retired, and no existing route or DTO changes. |
| Website marketing surface | N/A until v1 of the standard (D33). |
| Context map | Tracker integration, and Organisation setup for the stored list. No new context, edge or event. New words: *Allowed folder* and *Card folder on disk*. UI surface: Settings › System › Connections, and the existing connection page. |

## Improvement items before this Epic

**F5 (2027-01-01), judged from the titles of the open items:** none before, none during. #6966 and #6977 touch neighbouring code only.

**F2 (2026-12-24):**

Judged from the ADO descriptions only, not from the briefs. **Before:** none. **During:** #6967 (tracker connections move
to GraphQL) covers the connection page that F2 extends; whichever comes second follows the first. **Unrelated:** #6378,
#6380, #6652, #6723, #6740, #6808, #6870, #6977.
