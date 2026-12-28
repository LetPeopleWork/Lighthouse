# Feature delta: epic-6749-connect-llm (DISCUSS)

ADO Epic #6749 "Connect your LLM to Lighthouse in one minute". Job:
`job-assistant-user-reach-lighthouse-from-the-assistant-i-already-use` (`docs/product/jobs.yaml`, VALIDATED at low
confidence). Predecessors: `diverge/` in this folder (recommendation, Host correction) and the maintainer decisions
M1-M6 in the job's note and in the DISCUSS dispatch of 2026-12-08.

Status: **DISCUSS closed for Epic A (#6749) on 2026-12-08**: maintainer decisions D1-D26 recorded, independent PO
review conditionally approved and its 12 findings applied. Epics B (#6834), C (#6835) and D (#6836) refresh their
values here when picked up. Nothing is agreed by the maintainer unless it is marked Confirmed. Jev: not used (`"jev": "unauthorized"`).

**Changed on 2026-12-28 (maintainer, D27-D36):** six Epics instead of four. The tools of Epic A follow workflows, the
skills of Epic B are reworked, and a new Epic E (#7007) retires the CLI, the old MCP packages and the REST API. Before
DESIGN, Epic A had a short DISCUSS refresh of its tools (done). Microsoft Copilot is Epic F and waits for demand. Where older text below disagrees,
D27-D47 win. Later the same day Epic A became smaller (D37-D47): an API key instead of a browser sign-in.

## Request (quoted unchanged from `diverge/request.md`)

source: requester-verbatim (ADO User Story #6736, written by the maintainer, folded into Epic #6749)

> Right now we have the CLI and MCP separate. for the CLI this makes perfect sense. However, I wonder whether MCP could
> move (back - it's been like this once) to the Lighthouse server itself.
>
> First step would be to check whether this makes sense, what we would gain and lose if we do this, and then create a
> plan to move it to the "backend".
>
> In general it seems like a smarter idea, we could toggle it on/off on the server (admins) and people could connect,
> e.g. also add a prompt to copy paste to connect to it and it will serve the skills as well #6709 so it's all in one
> package.
>
> It may also make it easier to connect to Lighthouse via Microsoft Copilot (that case is key I think).
>
> It would also help to at least have the MCP always in sync with the version, which is good. And we may have different
> kind of "methods" in MCP, we do not have to mirror the API, but can have custom calls, e.g. get team by name is a
> single call rather than mutliple...

source: requester-verbatim (ADO User Story #6747, written by the maintainer, folded into Epic #6749)

> Once we have the new "multi-level" structure it would be neat to be able to setup Lighthouse via AI, for this we
> should offer a skill. It should guide the user on the different options/levels, how to configure things etc.
>
> Two use cases in mind:
> - A user that is not sure how to set it up: get help what to set where
> - A user that has also connections (e.g mcp with jira) where the LLM could fetch things on it's own and set up
>   lighthouse accordingly.
>
> Together with a skill, of course the relevant functions should be exposed in the MCP

source: requester-verbatim (chat, 2026-12-08)

> multiple people mentioned that they use mainly MS Copilot (namely [two enterprise customers]), some of their
> engineers have other solutions,b ut at least some stakeholders would access lighthouse through copilot. this has been
> int he last 2 months.

(Customer names replaced by the host: customer identifiers stay out of git.)

source: requester-verbatim (chat, 2026-12-08)

> well we know of other customers that certianly use our skills and the mcp, so for sure there is usage and demand will
> only grow. it's why we feel it is now the time to improve this.

## Host summary of the Epic

source: host-summary (ADO Epic #6749 description, as drafted with the maintainer)

> Goal: an admin turns MCP on in Lighthouse. Any user copies one command from the Lighthouse UI and runs it in their
> LLM (Claude Code, OpenCode, GitHub Copilot, Microsoft Copilot, ...). About 1 minute later the Lighthouse skills are
> available and already point at their instance. With the setup skill, a new user has Lighthouse configured in about
> 5 minutes.
>
> First-cut scope: MCP runs inside the Lighthouse server with an admin on/off toggle; the server serves the skills over
> MCP (Skills extension) with the instance URL written in, Standalone being its own case (a local file and its port);
> a copy-paste connect command per common LLM host shown in the UI; a setup skill plus the MCP tools it needs to
> configure units, levels and connections.
>
> Open questions: how MCP authenticates (RBAC, API tokens); what happens to the separate Clients MCP package (stdio,
> MCPB, mcp-http); which hosts get a ready-made connect command; usage-data event.
>
> Update 2026-12-03 (prospective customer's security review): the API accepts IdP bearer tokens whenever
> authentication is on, and checks the audience only when one is configured (empty by default). With Entra, all apps in
> a tenant share issuer and keys, so a token for another app is accepted. Decide in this Epic: is a bearer scheme still
> needed once MCP moves into the server? If not, remove it; if yes, accept bearer only when an audience is configured
> and reject tokens for other applications.


## Evidence added during DISCUSS

| Id | Fact | Source |
|---|---|---|
| E1 | Today the server picks a sign-in scheme per request: `X-Api-Key` header → API key; `Authorization: Bearer` → IdP JWT; else the session cookie (browser, OpenID Connect sign-in). | `Modules/Access/Adapters/Http/SmartAuthSchemeSelector.cs`, `Program.cs` |
| E2 | The JWT bearer scheme checks the audience only when `Audience` is configured (`ValidateAudience = !string.IsNullOrWhiteSpace(authConfig.Audience)`). This is the security-review finding (O9). | `Program.cs` |
| E3 | An API key is stored as a salted hash with an owner (user profile or subject) and a last-used time. It has **no expiry** field today. The plain key cannot be shown again. | `Models/Auth/ApiKey.cs` |
| E4 | Sign-in modes: Enabled, Disabled (config off, **or any Standalone build**), Blocked (no Premium licence), Misconfigured. So Standalone never has sign-in, and sign-in needs Premium. | `Modules/Access/Application/AuthModeResolver.cs` |
| E5 | Today's stdio MCP finds a running Standalone through `standalone.lock.json` in the user's Lighthouse config folder (the port it listens on). | lighthouse-clients `packages/mcp-stdio/README.md` |
| E6 | mcp-http today refuses Refinement votes on an instance without sign-in, because a shared server cannot tell people apart; with sign-in it needs the caller's own credential. | lighthouse-clients `packages/mcp-http/README.md` |
| E7 | Today's MCP asks the usage-data question once through the assistant (elicitation). An in-server MCP is covered by the instance's own usage-data setting. | `packages/mcp-stdio/README.md`; `docs/settings/usagedata.md` |
| E8 | Server side: `ModelContextProtocol.Extensions.Skills` 2.4.x exists beside `ModelContextProtocol.AspNetCore` 2.4.1; experimental (`MCPEXP005`), extension text beta (Host correction, M4). | `diverge/recommendation.md` |
| E9 | Client side (maintainer, 2026-12-08): Microsoft Agent Framework blog "Discover agent skills from MCP servers in .NET" (2026-07-28, https://devblogs.microsoft.com/agent-framework/discover-agent-skills-from-mcp-servers-in-net/). `Microsoft.Agents.AI.Mcp` (prerelease, experimental) lets a .NET agent load skills from any MCP server; skills are listed at `skill://index.json`, as `skill-md` (SKILL.md plus sibling files as MCP resources) or `archive` (unpacked locally, scripts never run); content comes "through the authenticated MCP connection". So the Microsoft agent ecosystem also reads skills over MCP. It says nothing about the server side or about writing the instance URL into a skill when it is served: that stays an Open DESIGN question (Q8). | maintainer message |
| E10 | Copilot Studio takes an API key in a header of free name, or OAuth 2.0 (dynamic discovery, dynamic, manual). Claude Code, VS Code / GitHub Copilot and OpenCode take a URL plus OAuth in the browser, or a URL plus a header. | `diverge/competitive-research.md` (F and S sources) |
| E11 | The served skills today: `lighthouse`, `lighthouse-daily-flow-review`, `lighthouse-refinement`, `lighthouse-reports`. | lighthouse-clients `skills/` |

## Job and outcomes

Job story (unchanged from `jobs.yaml`): When I want answers from Lighthouse while I work in the assistant my
organisation already gives me, I want to connect that assistant to my Lighthouse in about a minute, without installing
or hosting anything, so I can ask about my Teams' and Portfolios' flow and forecasts where I already am, and a
colleague can do the same by copying what I did.

| Id | Outcome (actor → observable result) | Source | Target / baseline |
|---|---|---|---|
| OC-1 | A System Admin switches the assistant connection (MCP) on or off for the instance. | #6736 "toggle it on/off on the server (admins)" | none supplied |
| OC-2 | Any user copies one connect command from the Lighthouse UI, runs it in their assistant, and can ask Lighthouse questions about 1 minute later. | Epic goal | 1 minute (Epic); **no baseline** |
| OC-3 | The assistant has the Lighthouse skills, already pointing at the user's instance, with no separate install. | #6736 "serve the skills as well", Epic | none supplied |
| OC-4 | The assistant answers with one call where the web needs several (for example a Team by name). | #6736 "get team by name is a single call" | none supplied |
| OC-5 | The tools and skills are always the server's version. | #6736, M1 | by construction |
| OC-6 | A new user gets Lighthouse configured with the assistant's help in about 5 minutes: units, levels, connections. | #6747, Epic | 5 minutes (Epic); **no baseline** |
| OC-7 | The server accepts no sign-in token that was issued for another application. | Epic update 2026-12-03 (O9) | by construction |

Motivation supplied: Copilot-first stakeholders at two enterprise customers (O8, "that case is key I think"); existing
use and expected growth (O10). Emotion: "not supplied" by any user; the job's emotional dimension is a DISCOVER
statement, not a user's account.

Usage data: the events that would show OC-2, OC-3 and OC-6 (assumptions A1, A2, A4) are decided in DEVOPS, not here.

## Journey

Emotion at each step: not supplied.

```
 System Admin                   Any user                        Assistant (Claude Code, VS Code, OpenCode, Copilot Studio)
 ─────────────                  ────────                        ───────────────────────────────────────────────────────────
 1 Access → Assistants:
   switch MCP on  ───────────►  2 opens "Connect your assistant"
                                  (user menu, D20), copies the
                                  one connect command (D17)  ──► 3 runs the command; the assistant adds Lighthouse
                                                                 4 sign-in on: browser opens on the instance's usual
                                  signs in as themselves ◄──────   sign-in (or the API-key path, see V-C);
                                                                   sign-in off: no sign-in asked (D26)
                                                                 5 (Epic B) skills arrive, already pointing at this
                                                                   instance
                                                                 6 user asks "how is Team Phoenix doing?" → answer
                                                                   within the user's own permissions
 (new instance)                 7 user asks the assistant to set
                                  Lighthouse up                ──► 8 setup skill interviews, proposes, then creates
                                                                   units, levels, connections after the user agrees
```

Every step has an exit: MCP off → step 2 shows why and who can switch it on; sign-in refused → the assistant shows the
refusal and the user can retry; switched off, then on again → every session ended, the next call asks for a browser
sign-in again (D24); sign-in turned on while connected → the next call says "sign in required" and the user signs in
through the browser (D25); sign-in off → no sign-in step, the switch is the only control and the connect page says so
(D26); a host without served skills → tools still work and the connect page says how to get the skills (Epic B); no
permission → the answer names what is missing.

## Values (proposed Epic split, see "Epic split")

### V-A: Ask your Lighthouse from your assistant (Epic A)

> **Changed on 2026-12-28 (D37-D47):** no browser sign-in in this Epic. A person connects with a Lighthouse API key, or without one where sign-in is
> off. A-P3, A-P6 and A-P7 read "API key" for sign-in and token; A-P2 loses its message; A-P10 and A-P11 fall away; C-P3 and C-P4 join.

Included: MCP endpoint inside the Lighthouse server (M1); System Admin on/off switch under Access, default off (D9,
D10); browser sign-in through the instance's normal login, then a Lighthouse-issued token for `/mcp` (M2, D15); calls
run as the signed-in person under today's RBAC (D11); one copy-pasteable connect command for every assistant (D17) on
"Connect your assistant" in the user menu (D20); the tools of D21 (Teams and Portfolios by name, flow metrics,
forecasts, refinement and reports); the IdP bearer removed from the REST API (D16, OC-7).
Excluded: served skills (V-B); API key and Standalone paths (V-C); setup tools (V-D); Microsoft 365 Copilot
declarative agents (M5).

Promises:

| Id | Promise | Sad paths stated |
|---|---|---|
| A-P1 | A System Admin sees the MCP switch and turns it on or off; the change applies to the next assistant call without a restart (Proposed). | A user who is not a System Admin cannot change it. |
| A-P2 | When MCP is off, an assistant call is refused with a message that says MCP is switched off on this Lighthouse and that a System Admin can switch it on; the connect page says the same and shows no command. | MCP switched off. Whether the "switched off" reason is shown to a caller who is not signed in is a DESIGN open item (below). |
| A-P3 | (Sign-in on.) A user adds Lighthouse to their assistant with the one copied connect command (D17); the first call opens the browser on the instance's usual sign-in, and after it the assistant calls Lighthouse as that user with a Lighthouse-issued token (D15). Sign-in off: A-P12. | Refused or cancelled sign-in: the assistant gets no access and the user can start again. |
| A-P4 | Every tool answers only with what the user may see or do in the web. | Something the user may not see answers "not found", like something that does not exist. When a visible unit needs a further right, such as voting, the tool names the missing right. |
| A-P5 | "Get Team by name" (and Portfolio by name) answers in one call. | No match or several matches: the tool lists the candidates. |
| A-P6 | A sign-in that has expired or been revoked is refused; the assistant can sign in again through the browser. | Expired/revoked token. |
| A-P7 | The REST API accepts no IdP bearer token (D16). `/mcp` accepts only tokens Lighthouse issued itself (D15); a token issued for another application is refused. | Token for another app; a bearer on the REST API. |
| A-P8 | The connect page states, beside the one command (D17), what an assistant needs: remote MCP with browser sign-in, and (Epic B) served skills. A user whose assistant lacks one learns it there before trying (Proposal). | Older/unsupported host: its own connect attempt fails; the page has already named what is needed. |
| A-P9 | On an instance with sign-in in Blocked or Misconfigured mode, MCP refuses calls. | The call is refused with the same reason the web shows for Blocked or Misconfigured. |
| A-P10 | Switching MCP off ends all MCP sessions; after it is switched on again, everyone signs in again (D24). | An old token presented after off → on is refused. |
| A-P11 | When sign-in is turned on while an assistant is connected, its next call is refused with "sign in required" until the user signs in through the browser (D25). | Session started while sign-in was off. |
| A-P12 | With sign-in off, the MCP switch is the only control: no browser sign-in is asked (D15, D26), and the connect page says that anyone who reaches the server can use it. | — (same trust as the web UI on that instance) |

Open within V-A (owner DESIGN, from the V-A exploration below): does a running tool call finish or stop when its
token expires or the switch goes off (finding 2); is RBAC read on every call or cached with the token (finding 7); may
the "switched off" reason be shown before an auth error, to a caller who is not signed in (finding 8); where do
Blocked and Misconfigured sit in the order against the switch (finding 9).

#### Tools of Epic A (D33, 2026-12-28)

Derived from the four skills in lighthouse-clients. Tools return facts and Lighthouse's own verdicts; the skills hold the
know-how: what an assessment needs, how to read it, when to dig deeper, what to suggest. Tools take names, not IDs, work
for a unit on any level, and say so when something does not exist on that level (SLE Risk is Teams only today).

| Tool | Question | Returns |
|---|---|---|
| Find | Which units can I see? | units and items by name, with their level |
| Unit today | How are we doing? What needs attention? | items in progress with age, blocked since and for how many days, stale reason, SLE Risk, link; SLE; WIP limit; chart signals, since when and for how many working days |
| Forecast | When will it be done? | at least two likelihoods, for a number of items, a date, a feature or a delivery |
| Refinement | Are we ready for refinement? | ready count, range, verdict, votes, open questions |
| Vote / Comment / Take back | My vote | three writes, each only after the user's OK |
| Unit details | Tell me more about this unit | one metric and period with the items behind it, time in state included |
| Item details | Tell me more about this item | history, age, child items |

- No comparison with the period before: inside the process limits there is nothing to explain, so the tool returns the
  signals Lighthouse finds.
- Not covered at first (D34): reports, forecast backtests, a delivery's history. The GraphQL fallback reaches only what has
  moved to GraphQL.

### V-B: Your assistant knows Lighthouse, for your instance (Epic B)

Included: the four existing skills (E11) served over the MCP connection (M4), with the instance URL written in; they
change with the server version; the connect page says which hosts load served skills; the skills are reworked around the
workflows and tools of V-A (D29); when no tool can do what the user needs, a skill points to the GraphQL API (D30).
Excluded: a new skill (the setup skill is V-D); the deprecation notices (V-E, D28).

| Id | Promise | Sad paths stated |
|---|---|---|
| B-P1 | After connecting, the assistant lists the Lighthouse skills without any install, and they name this instance's URL. | — |
| B-P2 | After a server upgrade the assistant gets the new skills on its next fetch. | — |
| B-P3 | A host that does not load served skills still gets the tools; the connect page tells the user how to add the skills by hand for that host. | Skills not supported by the host. |
| B-P4 | Moved to V-E as E-P1 (D28). | — |
| B-P5 | When no offered tool can do what the user asks, the skill points the assistant to the GraphQL API with the user's API key (D30, D32). | No key, or the assistant cannot send web requests: the skill says what is missing. |

### V-C: Connect without browser sign-in: API key and Standalone (Epic C)

> **Moved into Epic A on 2026-12-28 (D38).** C-P2 is dropped (D40). Copilot Studio (C-P1) is in Epic F. Standalone: the text says where to find the current
> port (D44).

Included: an API-key option the user picks (for example Copilot Studio) (M2); the Standalone desktop app as its own
case on its local port (Epic).
Excluded: the one-minute goal for the API-key path (M2); declarative agents (M5).

| Id | Promise | Sad paths stated |
|---|---|---|
| C-P1 | A user picks "API key" on the connect page and connects Copilot Studio with a key they own; calls run with that key's owner and permissions. | Missing permission as A-P4. |
| C-P2 | (Proposed, only if cheap, M2) The connect page creates a new key for the user and shows a ready command with it once. | Lighthouse keeps only a hash (E3), so a copied command always means a new key. |
| C-P3 | A revoked or deleted key is refused at once. | Revoked key. Expiry does not exist today (E3); Q9. |
| C-P4 | On Standalone, the connect page shows the command with the local port the app is using now; a local assistant connects with no sign-in (E4). | Port changed since the command was copied: the call fails, and the page shows the new command. Cloud assistants (Copilot Studio) cannot reach a local port: the page says so. |

### V-D: Set Lighthouse up with your assistant (Epic D)

Included: a setup skill that guides the user through levels, units (Teams, Portfolios) and connections, with two cases
(#6747): (1) a user who is not sure what to set where, (2) a user whose assistant also has other connections (for
example a Jira MCP) and fetches facts there itself; the MCP tools the skill needs, calling the same application
services as the UI (same rules and permissions).
Excluded: anything the UI cannot do; secrets typed into the chat: credentials are entered in the UI only (D14,
Confirmed).

| Id | Promise | Sad paths stated |
|---|---|---|
| D-P1 | A user asks the assistant how to set Lighthouse up and gets an explanation of levels, units and connections for their instance. | — |
| D-P2 | The assistant creates or changes a Team, Portfolio, level or connection mapping only after it showed its plan and the user gave one OK for the whole plan; changing or deleting anything that exists needs its own OK (D13, Confirmed). | Missing permission: refused as in the UI. Invalid settings: refused with the same rule message the UI shows (#6781 first). |
| D-P3 | In case 2 the assistant reads the tracker through the user's other connection and proposes a matching set-up. | The other connection is missing: the skill falls back to case 1. |
| D-P4 | A change that conflicts with an edit made meanwhile (compare-and-set, 409 today) is refused and the assistant reads again. | Concurrency. |

### V-E: One way to connect, one API (Epic E)

Included: deprecation notice, then freeze, for the CLI and the Clients MCP packages (stdio, MCPB, mcp-http) (D18);
migration help; removal of the CLI and those packages; removal of the REST API, the OpenAPI document and its check
(Story #6969, moved from Epic #6959).
Excluded: moving modules to GraphQL (Epic #6959). It does not wait for V-D.

| Id | Promise | Sad paths stated |
|---|---|---|
| E-P1 | Users of the CLI and the Clients MCP packages see a deprecation notice that names the replacement: the built-in MCP, or GraphQL for scripts. | Time between notice and removal: Open (Q14). |
| E-P2 | After the removal, the MCP server inside Lighthouse is the one way to connect an assistant, and GraphQL is the one API. | A script that still calls REST fails; the release notes announce it first. |

### V-F: Connect Microsoft Copilot (Epic F, #7008, waits for demand)

Included: Copilot Studio and Microsoft 365 Copilot (declarative agents). Moved here from V-A and V-C (D36).

What Microsoft's documentation says (read 2026-12-28, nothing tested): both support OAuth with dynamic client registration.
Microsoft 365 Copilot requires a client secret at registration and refuses API keys for MCP; Copilot Studio accepts them.
The MCP specification (draft) marks dynamic client registration as deprecated in favour of Client ID Metadata Documents.
Open: does either accept Lighthouse as the authorization server; does Copilot Studio sign in each user separately.

Browser sign-in moved here from Epic A on 2026-12-28 (D37). What was learned while designing it, all read in documentation, nothing tried:

- Lighthouse would be a small OAuth server of its own: metadata at two fixed addresses, PKCE, an Allow page on every sign-in, tokens looked up in the database.
- An assistant makes itself known by registering, or by a document its maker publishes. The MCP specification of 2026-07-28 deprecates registration, but keeps it at
  least twelve months. Claude Code, Claude Desktop, VS Code, OpenCode and Cursor (now Grok Build) document registration; the first four also the documents.
- Offering documents means that Lighthouse opens an address a stranger chose, and fails without internet access. Assistants prefer documents when both are offered, so
  offering both would break instances without internet access. Registration alone needs no outgoing call, and can work without storing anything (RFC 7591, A.5.2).
- The main danger is a link that makes a signed-in person allow a stranger's program. The Allow page has to show where the answer goes and warn when that is not this computer.
- The address in the token must be the one the assistant uses (RFC 9728), so `Lighthouse:BaseUrl` starts to matter.
- Ending all sign-ins with the switch needs care with several processes: a token issued at that moment must not survive. A count taken when the person clicks Allow solves it;
  deleting rows does not.

## Epic split (Proposal, for the maintainer)

> The slices of A are now those under DESIGN, and C has moved into A (D38).

Each Epic ships alone and adds value alone; dependencies point one way only (A ← B, A ← C, A + B ← D, A + B + C ← E). Slices run Epic by
Epic. Slice 1 of each is the walking skeleton through the real port.

| Epic | Value alone | Slices (≤5) | Depends on |
|---|---|---|---|
| A. Ask your Lighthouse from your assistant | Any user asks their instance live from their assistant, signed in as themselves, with nothing to install; and the bearer gap is closed | A1 skeleton: admin switch on → the one connect command (form sketched at DELIVER start) → browser sign-in → "list my Teams" answers under RBAC. A2 refusal ladder, one observable: every refusal names its reason — MCP off (A-P2), switched off ends sessions and an old token after off → on is refused (D24), refused or expired sign-in (A-P6), "sign in required" after sign-in turned on (D25), missing permission (A-P4), Blocked/Misconfigured (A-P9), bearer removed from the REST API and other-app token refused (D16, A-P7). A3 connect page with the one connect command (D17). A4 the user asks how a unit is doing, what needs attention and for more details, and gets answers matching the web (Find, Unit today, Unit details, Item details). A5 the user asks when it will be done and whether refinement is ready, and votes after their OK (Forecast, Refinement, votes). | — |
| B. Your assistant knows Lighthouse | Skills arrive with the connection, point at the instance, and follow the version | B1 skeleton: one skill (`lighthouse`) served with the instance URL, listed by Claude Code. B2 all four skills; host-without-skills message. B3 the skills reworked around the workflows of A, with the GraphQL fallback (D29, D30). | A |
| C. Connect with an API key, or to Standalone | Copilot Studio users and Standalone users can connect | C1 skeleton: Copilot Studio connects with a user's API key, answers under RBAC. C2 (if cheap) ready command with a new key. C3 Standalone command with the live local port. | A |
| D. Set Lighthouse up with your assistant | A new user gets a configured Lighthouse from a conversation | Before: improvement #6781. D1 skeleton: setup skill explains the instance and creates one Team after the user agrees. D2 Portfolios and levels. D3 connections and their mapping. D4 case 2, from another connection (Jira MCP). | A, B |
| E. Retire the CLI, the old MCP packages and the REST API | One way to connect and one API; nothing separate to install or update | Sliced at its own DISCUSS. The clients go first, REST last (#6969). | A, B, C; for REST also Epic #6959 |

Why this cut: V-B without V-A has no connection to serve skills over, so B follows A; Standalone and API key are
alternative paths into the same endpoint, so they stay out of A's skeleton; D needs a served skill (B) and the
endpoint (A). Alternative (Proposed, not recommended): fold C into A when Copilot Studio is the first customer need,
because the Copilot case is "key" (#6736); A would then exceed 5 slices unless A5 moves out.

ADO (2026-12-08): A = Epic #6749 (title kept), B = Epic #6834, C = Epic #6835, D = Epic #6836, each linked Related to
#6749. E = Epic #7007 (2026-12-28). No Stories yet: they are created when an Epic is picked up. Improvement Story #6717 set to Removed (D19).

Improvement items (M6, Confirmed, each its own item, never inside feature commits): #6781 before D; #6386/#6387 during
A4/A5/D per capability a tool needs; #6540 during D3 (and A if a tool reads one connection).

## Decisions

| Id | Title (≤8 words) | Status | Reason / owner |
|---|---|---|---|
| D1 | MCP runs inside the Lighthouse server | Confirmed (M1) | always the server's version; custom calls allowed |
| D2 | Browser sign-in is the default path | Moved 2026-12-28 to #7008 → D37 | same method as the instance's web UI |
| D3 | API key is a second, chosen path | Superseded 2026-12-28 → D37 | Copilot Studio; one-minute goal not required |
| D4 | Ready command with new key, if cheap | Superseded 2026-12-28 → D40 | DESIGN judges "cheap" |
| D5 | Clients MCP packages and CLI deprecated | Confirmed (M3) | not developed further; timeline Q4 |
| D6 | Skills are served over MCP | Confirmed (M4) | key part of the value |
| D7 | Declarative agents are out of scope | Confirmed (M5) | no bearer kept for them |
| D8 | Improvement items run on their own | Confirmed (M6) | #6781 before D; #6386/#6387, #6540 during |
| D9 | MCP switch defaults to off | Confirmed (maintainer, 2026-12-08) | an admin decides to let assistants in (A3 assumption); owner maintainer |
| D10 | MCP switch lives under Access | Confirmed (maintainer, 2026-12-08) | ADR-271: Access holds "who may do what"; owner maintainer |
| D11 | Tool calls use today's RBAC unchanged | Confirmed (maintainer, 2026-12-08) | no new role or permission; owner maintainer |
| D12 | Four Epics: A, B, C, D | Confirmed (maintainer, 2026-12-08) | split as proposed, A → B → C → D |
| D13 | One OK per plan before writes | Confirmed (maintainer, 2026-12-08) | the assistant shows a plan and writes after one OK for the whole plan; changing or deleting anything that already exists needs its own OK (Q5) |
| D14 | No secrets typed into the chat | Confirmed (maintainer, 2026-12-08) | connection credentials entered in the UI only (Q7) |
| D15 | Lighthouse issues its own MCP tokens | Moved 2026-12-28 to #7008 → D37 | browser sign-in through the instance's normal login, then a Lighthouse-issued token for `/mcp` (Q2); sign-in off and Standalone: no sign-in, as the web UI |
| D16 | Bearer removed from the REST API | Confirmed (maintainer, 2026-12-08) | browser = cookie, scripts = X-Api-Key, MCP = own tokens (Q1); announce for unknown bearer users |
| D17 | One copy-pasteable connect command | Superseded 2026-12-28 → D39 | one command for every assistant, not one per host (Q3); exact form sketched at DELIVER start |
| D18 | Deprecation = notice, then freeze | Confirmed (maintainer, 2026-12-08) | notice in README, npm deprecate, start-up line; security fixes only; removal date later (Q4) |
| D19 | Improvement Story #6717 removed | Confirmed (maintainer, 2026-12-08) | Clients deprecated (Q6); host sets it Removed in ADO |
| D20 | Connect page in the user menu | Superseded 2026-12-28 → D43 | "Connect your assistant", shown when MCP is on; ADR-271 note (Q10) |
| D21 | First tools: all four groups | Confirmed (maintainer, 2026-12-08) | Teams and Portfolios by name, flow metrics, forecasts, refinement and reports, across A4 and A5 (Q12) |
| D22 | API key expiry decided in Epic C | Superseded 2026-12-28 → D38 | Q9 stays Open until Epic C |
| D23 | Copilot Studio key model: spike in C | Confirmed (maintainer, 2026-12-08) | short probe at Epic C's start; A and B do not depend on it (Q11) |
| D24 | Switching MCP off ends all sessions | Superseded 2026-12-28 → D41 | every MCP token is revoked; after switch-on each user signs in again (V-A exploration finding 3) |
| D25 | Sign-in turned on: next call signs in | Superseded 2026-12-28 → D41 | connected assistants are refused with "sign in required" until a browser sign-in (finding 5) |
| D26 | Sign-in off: the switch is the only control | Confirmed (maintainer, 2026-12-08) | same trust as the web UI on that instance; the connect page says anyone who reaches the server can use it (finding 6) |
| D27 | Five Epics: E added to A-D | Confirmed (maintainer, 2026-12-28) | replaces the count in D12; small Epics are fine as long as each could be released on its own |
| D28 | Epic E retires clients and REST together | Confirmed (maintainer, 2026-12-28) | notice, migration help and removal in one place; takes the notice from B and #6969 from Epic #6959 |
| D29 | Tools and skills follow workflows | Confirmed (maintainer, 2026-12-28) | not a mirror of the API; replaces the tool groups of D21 and the "no rewriting" limit of V-B; the workflows are chosen in A's DISCUSS refresh |
| D30 | Skills fall back to GraphQL | Confirmed (maintainer, 2026-12-28) | worst case, when no offered tool can do it |
| D31 | Copilot spike at the start of A | Superseded 2026-12-28 → D36 | no spike in A |
| D32 | GraphQL fallback uses the user's API key | Confirmed (maintainer, 2026-12-28) | same `X-Api-Key` header and permissions as REST today; no extra query tool |
| D33 | Nine tools, one per question | Confirmed (maintainer, 2026-12-28) | see "Tools of Epic A"; replaces the four groups of D21 |
| D34 | Reports and "why is this slow" wait | Confirmed (maintainer, 2026-12-28) | no tool of their own in A; reports go through the GraphQL fallback (D30), to be looked at again before Epic E removes the old packages |
| D35 | Refresh and blackout edits move to D | Confirmed (maintainer, 2026-12-28) | they change data; A writes only refinement votes, comments and take-backs |
| D36 | Microsoft Copilot is its own Epic F | Confirmed (maintainer, 2026-12-28) | Copilot Studio and Microsoft 365 Copilot, #7008, after A, B and C and only on concrete demand; A keeps it possible but builds and tests nothing for it; replaces D7, D23 and D31. GitHub Copilot stays in A |
| D37 | API key instead of browser sign-in | Confirmed (maintainer, 2026-12-28) | `/mcp` takes the existing `X-Api-Key` where sign-in is on, and no key where it is off. Browser sign-in, Allow page, client registration and Lighthouse-issued tokens wait for #7008, together with Microsoft Copilot |
| D38 | API key and Standalone move into A | Confirmed (maintainer, 2026-12-28) | they are the whole way to connect now; Q9 (key expiry) stays open |
| D39 | One text to copy, for any assistant | Confirmed (maintainer, 2026-12-28) | copied with one click and pasted into the assistant, which does the rest; one text for sign-in on, sign-in off and Standalone, only its content differs. Lighthouse keeps no list of assistants. The page is the text and a copy button |
| D40 | The text guides to an API key | Confirmed (maintainer, 2026-12-28) | copying creates nothing; the text links to Access → API Keys and the assistant guides the person. Nothing changes about API keys |
| D41 | Switched off means `/mcp` is not there | Confirmed (maintainer, 2026-12-28) | no message of its own and no order of refusals; the assistant deals with it. Changes A-P2; A-P10 and A-P11 fall away |
| D42 | No Premium rule for MCP | Confirmed (maintainer, 2026-12-28) | sign-in needs Premium already |
| D43 | Connect icon beside Documentation | Confirmed (maintainer, 2026-12-28) | shown only while MCP is on; a person can hide it |
| D44 | The desktop app stays as it is | Confirmed (maintainer, 2026-12-28) | its port changes on every start; the text, and later the skill, says where to find it (`standalone.lock.json`) |
| D45 | No votes while sign-in is off | Confirmed (maintainer, 2026-12-28) | Lighthouse does not know who votes there; the tool points to the web app |
| D46 | Only blackout days are skipped | Confirmed (maintainer, 2026-12-28) | when counting working days in a row, as everywhere in Lighthouse; the skill is adapted in B |
| D47 | The bearer goes in its own slice | Confirmed (maintainer, 2026-12-28) | of Epic A, announced in the release notes |

## Open questions

| Id | Question | Owner |
|---|---|---|
| Q1 | Is a bearer accepted on `/mcp` only, or also on the REST API? (Either way: none without an audience; other apps' tokens refused.) | maintainer — **Resolved 2026-12-08 → D16** |
| Q2 | How does browser sign-in issue the MCP token: delegate to the instance's IdP with a required audience, or Lighthouse issues its own tokens (authorization server)? And what does an instance with sign-in off do (shared server cannot tell people apart, E6)? | maintainer, with DESIGN — **Resolved 2026-12-08 → D15** |
| Q3 | Which hosts get a ready-made command? Proposed: Claude Code, VS Code / GitHub Copilot, OpenCode (A), Copilot Studio as instructions (C). | maintainer — **Resolved 2026-12-08 → D17** |
| Q4 | Deprecation timeline and notice wording for the Clients MCP packages and the CLI. Does the CLI get a replacement, or only the notice? | maintainer — **Resolved 2026-12-08 → D18** |
| Q5 | What may the setup skill write without asking first? | maintainer — **Resolved 2026-12-08 → D13** |
| Q6 | Does improvement Story #6717 (Clients generate types from the OpenAPI document) become moot once the Clients are deprecated? | maintainer — **Resolved 2026-12-08 → D19** |
| Q7 | How does a connection's credential get in during set-up by assistant (UI only, or a tool)? | maintainer — **Resolved 2026-12-08 → D14** |
| Q8 | How is the instance URL written into a served skill: at serve time, or as a resource the skill reads? (E9 shows client side only.) | DESIGN |
| Q9 | Do API keys used by assistants need an expiry? (None exists today, E3.) | maintainer — Open until Epic C (D22) |
| Q10 | Where does the personal "Connect your assistant" page live? ADR-271 has no personal surface (user menu is Proposed). | maintainer — **Resolved 2026-12-08 → D20** |
| Q11 | Does Copilot Studio keep one key per end user, or one maker key for everyone? (Unverified; one key would break per-person RBAC.) | maintainer (customer check) — spike at Epic C start (D23) |
| Q12 | Which tools make the first set (A4/A5)? | maintainer — **Resolved 2026-12-08 → D21** |
| Q13 | How does an assistant sign in to GraphQL for the fallback (D30)? | maintainer: **Resolved 2026-12-28 → D32** |
| Q14 | How long do users get between the notice and the removal, and when is the GraphQL schema stable enough for scripts? | maintainer, at E's DISCUSS |

## Suggestions (explored, not in scope until selected)

- S1: Show "last used by assistant" on API keys and sessions, so a person can revoke a forgotten one.
- S2: Protected Resource Metadata on `/mcp` now, to keep the authorization-server door open (DIVERGE upgrade path).
- S3: (Moot under D17: one connect command for every assistant, no per-host commands.)
- S4: Origin check on Standalone's unauthenticated local port (DIVERGE item for DESIGN).
- S5: Rate limit per assistant session, like the API-key policy.

## Scenario exploration (Quint) per value

`quint` 0.33.1 is installed (probed). Exploration runs in a host-selected helper, not in the PO. Every value has stated
sad paths, so every value is relevant.

| Value | Relevant | Why | Questions for the helper |
|---|---|---|---|
| V-A | yes | switch off while a session is active; expired token mid-conversation; other-app token | switch off between two calls: is the second refused? A revoked sign-in during a long answer? |
| V-B | yes | server upgrade while a host holds old skills | skills fetched before upgrade, tool called after: which wins? |
| V-C | yes | Standalone port changes; key revoked | copied command after restart with a new port; key revoked between calls |
| V-D | yes | concurrent edit; refusal by rules; partial set-up | two writers on one level; set-up stops halfway: what does the user see, what can they do next? |

Status: V-A explored 2026-12-08 (below); V-B, V-C and V-D are explored at their Epic's refresh.

### V-A exploration (2026-12-08)

Helper run, not product decisions. Every status below is Suggestion or Open question; nothing is Confirmed.

- Quint: `quint` 0.33.1.
- Spec: `docs/feature/epic-6749-connect-llm/exploration/epic_a.qnt`. It models the MCP switch, sign-in mode, one session token (expired, revoked, foreign audience, issued while sign-in was off), the caller's RBAC permission, and one decision rule built from D9, D11, D15 and D16. Policy `keepTokens` (do tokens survive switch off, then on) is chosen non-deterministically at start because the product has not decided it.
- Typecheck: `quint typecheck epic_a.qnt` (clean).
- Safety: `quint run epic_a.qnt --init=init --step=step --invariant=safety --seed=0x6749a --max-steps=25 --max-samples=2000` gave "No violation found". `safety` says no call succeeds while the switch is off, without the permission, or (sign-in on) with a missing, expired, revoked or foreign token.
- Probes (each: `quint run epic_a.qnt --init=init --step=step --invariant=<name> --seed=0x6749a --max-steps=14 --max-samples=3000`): `w_oldTokenWorksAfterOffOn`, `w_refusedAuthAfterTwoCalls`, `w_refusedOffAfterTwoCalls`, `w_refusedPermAfterTwoCalls` (all violated, the trace is the scenario), `w_staleSessionAccepted` (no violation).
- Raw output: `run_safety.txt` and `run_<probe>.txt` in the same folder. Caveat: Quint printed its own seeds in the outputs (for example `0x684f3`), so the exact traces may not repeat from `0x6749a`; the verdicts will.
- Limit: the invariants restate the decision rule, so "no violation" shows the rule is consistent, not that the product behaves so. The value is in the probes and the open points.

Findings:

1. Given the switch is on and a valid token exists, when an admin turns the switch off and the assistant calls again, then the call is refused as "switched off" (RefusedOff), also with a valid token and the permission — status: Suggestion (matches A-P1 "next call, no restart").
2. Given a valid token and sign-in on, when the token expires or is revoked between two calls (also during a long answer), then the next call is refused as an auth failure (RefusedAuth) and a new token can be issued afterwards — status: Suggestion. A call already in progress is not modelled — status: Open question (owner: DESIGN): does a running tool call finish, or is it cut off when the token expires or the switch goes off?
3. Given a token issued while the switch was on, when the switch goes off and later on again, then in the trace the old token works again as long as nothing revoked it (`w_oldTokenWorksAfterOffOn` violated with `keepTokens` = true) — status: **Resolved → D24** (off ends all sessions). Was: Open question (owner: maintainer). Choices: (a) off then on keeps tokens: simple, but an admin who switched off to cut access sees old sessions return; (b) off ends all sessions: safer, every user signs in again. The model works with both; the product has not decided.
4. Given sign-in on, when a token issued for another application is presented, then it is refused (RefusedAuth), also with the switch on and the permission present (`noOkForeignWhenSignInOn` holds) — status: Suggestion (matches A-P7). With sign-in off the model has no audience check, because nobody signs in — status: Open question (owner: DESIGN): is a foreign bearer refused or ignored then? **Resolved by D16**: the REST API accepts no IdP bearer at all, and `/mcp` accepts only Lighthouse-issued tokens.
5. Given a session started while sign-in was off, when the admin turns sign-in on while the assistant is connected, then the model refuses the next call (RefusedAuth) until a browser sign-in; `w_staleSessionAccepted` found no accepted call — status: Open question (owner: maintainer). D15 says sign-in off means no sign-in; it does not say what happens to connected sessions when sign-in turns on. The model assumed "refuse until sign-in". **Resolved → D25.**
6. Given sign-in off, when a token expires or is revoked, then the model still lets the call through, since nobody is identified (the web UI works the same) — status: Open question (owner: maintainer): with sign-in off, is the switch the only control? **Resolved → D26.**
7. Given the switch is on and the permission is present, when the permission is removed between two calls, then the second call is refused (RefusedPerm; since 2026-12-28 the answer is "not found" when the unit is no longer visible, see A-P4) — status: Suggestion (matches A-P4). The model reads RBAC on every call — status: Open question (owner: DESIGN): is RBAC read per call, or cached with the token so a removal waits until expiry?
8. Given the switch is off and sign-in is on, when a call arrives with no or a bad token, then the model answers "switched off" first, not an auth error (order: switch, sign-in, permission) — status: Open question (owner: DESIGN): A-P2 wants the "switched off" message; answering it to a caller who is not signed in tells an outsider the state of the switch. Is that acceptable?
9. Given sign-in mode is Blocked or Misconfigured (A-P9), then this model cannot state an invariant, because the order against the switch and the "same reason the web shows" are not decided — status: Open question (owner: DESIGN).

## Example scenarios (Proposal values, not supplied)

```
Scenario: Delivery lead asks about a Team from their assistant
  Given a System Admin switched MCP on for this Lighthouse
  And Dana copied the connect command from "Connect your assistant"
  When Dana asks "how is Team Phoenix doing?" and signs in through the browser
  Then the assistant answers with Team Phoenix's flow metrics as Dana sees them in the web

Scenario: Assistant is refused while MCP is off
  Given MCP is switched off
  When Dana's assistant calls Lighthouse
  Then the assistant shows that MCP is off on this Lighthouse and that a System Admin can switch it on

Scenario: A token for another application is refused
  Given sign-in is on
  When a call carries a token issued for another application in the same tenant
  Then Lighthouse refuses it

Scenario: Setup asks before it creates
  Given Sam has no Teams yet and may create them
  When Sam asks the assistant to set up a Team for "Phoenix" on the Jira connection
  Then the assistant shows the Team it will create and creates it only after Sam agrees
```

## Context map (ADR-270, ADR-271)

| Item | Answer |
|---|---|
| Contexts touched | **Access** (sign-in for assistants, Lighthouse-issued MCP tokens, MCP switch, API keys, bearer removed from the REST API); **Organisation set-up** (setup tools write units, levels, mapping through its ports); **Tracker integration** (connection read/test for setup); read-only through their application services: **Flow metrics, Forecasting, Work Items, Promises** and **Refinement, Reports** (D21). Platform lane: usage data (DEVOPS). |
| New driving adapter | An **MCP endpoint** in the server, beside the public HTTP API: a second open host with its own published language (tools, skills). It calls the same application-service ports as the API controllers (no new domain). |
| New glossary terms (Access unless noted) | *Assistant* (the LLM host a user connects); *assistant connection (MCP)*; *MCP switch*; *connect command*; *served skill* (platform-lane or a new "Assistant" adapter area, Open for DESIGN); *setup skill* (Organisation set-up). No new domain concept is proposed. |
| Domain events | Switching MCP off must end all sessions (D24): DESIGN chooses between an `McpSwitchedOff` domain event (the project default per ADR-270) and a direct revoke. Reacts to: `UnitDeleted` (existing, Access already cleans API-key rows). |
| UI surfaces (ADR-271) | MCP switch: **Access** (Confirmed D10). Connect page: "Connect your assistant" in the user menu (Confirmed D20); its API-key option links to Access → API Keys. |
| ADR-270 update needed | **Yes**, in two steps. Epic A adds the adapter edge "MCP endpoint (in server) → assistants" and records that the REST API takes no IdP bearer (D16). Epic E marks the "Public HTTP API → Lighthouse-Clients (CLI, MCP)" edge deprecated, then removes it (D18, D28). `ARCHITECTURE.md` §4 changes with each. |

## DISCUSS checklist (`.claude/skills/feature-checklists/SKILL.md`)

| Item | Answer |
|---|---|
| RBAC impact | Yes: one new System Admin action (MCP switch, system scope); every tool runs under the caller's existing permissions through `IRbacAdministrationService`; the UI derives gating from `useRbac()`; no new role (D11, Confirmed). |
| Lighthouse-Clients CLI / MCP | Yes: D16 removes the IdP bearer from the REST API, which ends mcp-http's OAuth pass-through mode (mcp-http is deprecated, D18) and any script that uses a bearer: announce it in the release notes and docs. Both Clients MCP and CLI are deprecated (M3, D18); Epic E ships the notice, needs a Clients release, and later removes them (D28); #6717 removed (D19). |
| Website marketing surface | Yes: "Connect your assistant in a minute" is worth a page; it hot-links a connect-page screenshot from `docs/assets/` made at finalize. |
| Context map | Answered above: Access, Organisation set-up, Tracker integration plus read contexts; new MCP endpoint adapter; ending sessions on switch-off is an `McpSwitchedOff` event or a direct revoke (DESIGN, D24); switch under Access; ADR-270 and `ARCHITECTURE.md` §4 updated with A (adapter edge, bearer off REST) and E (Clients deprecated, then removed, and REST gone). |

## Self-check

- Each request sentence maps to a promise or a reason: toggle → A-P1/A-P2; copy-paste prompt → A-P3; serve skills → B-P1; Microsoft Copilot → C-P1 (Copilot Studio; declarative agents out by M5); in sync with version → OC-5/B-P2; custom calls → A-P5; setup skill and its functions → V-D; two use cases → D-P1, D-P3; bearer decision → A-P7 (D16).
- No benefit claimed beyond O8, O10. Example names (Dana, Sam, Phoenix) are Proposals.

---

# DESIGN (2026-12-28, Proposed)

Designed against `origin/main` at `2f47124e2`. Decisions of record:
[ADR-306](../../product/architecture/adr-306-the-mcp-endpoint-is-a-second-way-in-over-the-same-application-services.md) (endpoint and tools) and
[ADR-308](../../product/architecture/adr-308-the-rest-api-takes-no-token-of-the-identity-provider.md) (bearer off REST). nwdes facts are recorded at the start of DELIVER.

## Wave: DESIGN / Shape

This diagram shows the parts of Lighthouse an assistant's request passes, from top to bottom. New parts are marked `*`.

```text
 Assistant                                Person's browser
    │ POST /mcp, X-Api-Key                    │ Connect page *, switch *
    ▼                                         ▼
 driving adapters      Platform/Host: /mcp *  (MCP on? API key?)      existing API
                       <Module>/Adapters/Mcp *  nine tools
    ▼
 application services  UnitLookup *  UnitToday *  SignalRuns *  ItemDetails *  RefinementContributions *
                       ManualForecasts (#6964); metrics, items, forecasts, refinement as they are
    ▼
 domain rules          SignalRun *  BlockedDays *
    ▼
 database              existing tables; one new row in the optional features
```

- **Unchanged:** API keys and their scopes, rights, sign-in, trackers, forecasts and metrics, GraphQL, the desktop app.
- **New outside calls:** none. **New tables:** none. **New package:** `ModelContextProtocol.AspNetCore` 2.5.0.
- **Paradigm:** object-oriented, as the project is.

## Wave: DESIGN / Decisions

| # | Decision | Reason |
|---|---|---|
| X1 | Tools live in `Adapters/Mcp` of the module that answers; the shared set-up in `Platform/Host` | Same pattern as GraphQL |
| X2 | The library runs without sessions, over HTTP POST | Its default, and it works with several processes |
| X3 | With sign-in on, `/mcp` takes the existing API key scheme and nothing else, so no cookie. With sign-in off it takes no key | A cookie would let a web page act for the person |
| X4 | The switch is a row in the existing optional features (`OptionalFeature`), key `McpEndpoint`, off by default. While it is off, `/mcp` answers 404, with or without a key: the switch is checked before the sign-in, because the usual order would answer 401 first | Stored, protected (System Admin), readable by every signed-in person and logged already. The old key `McpServer` stays on the list of rows that start-up removes: an instance updated from a very old version could still have it switched on |
| X5 | The switch is shown under Settings → Access → **API Keys**, to System Admins | The tab "System-wide access" exists only while rights management is on, so nobody could switch MCP on in the desktop app or with sign-in off |
| X6 | A blocked or misconfigured sign-in refuses `/mcp` with the web's sentence, and this is checked before the key | A misconfigured sign-in has no key scheme registered at all, so asking for a key there would end in an error 500 |
| X7 | A name finds only what the caller may read, for units, items and Deliveries alike. "Not found" is one answer for "does not exist" and "not yours" | Anything else tells which names exist |
| X8 | Every answer that names **another** unit (on an item, a Feature, a Delivery or a forecast) leaves out the ones the caller may not read, through `IUnitsOpenToReaderQuery` | The web filters them too; without this, names would leak through the tools |
| X9 | Every request that carries an `Origin` header is refused with 403 | Only a browser sends one, and assistants are not web pages. Comparing it with Lighthouse's own address would not stop a forged host name. This protects `/mcp` only: with sign-in off, a web page can still reach the REST API, as today |
| X10 | Votes, comments and take-backs ask for the same right (`TeamContribute`) and have the same rate limit as on the web | Both sit on the web's controller today and would be lost when only its rules move. All tools share one address, so the limit is applied inside these three tools, not on `/mcp`. The rights check is built so that the set-up tools of Epic D can use it too |

**Formal model:** none. Switch and key are looked up on every request and nothing is kept between two requests, so no order of events is left to check.

## Wave: DESIGN / API keys as they work today

- A key's scopes are roles: System Admin for everything, or Viewer or Admin on one unit. **A key without a scope can do what its owner can do.**
- **Viewer is enough for all nine tools:** reading needs it, and so does voting (`TeamContribute` asks for read rights only). No new scope is needed.
- No scope covers "read all units". So the text recommends no scope, and names Viewer on each unit for whoever wants to limit the assistant. A key also opens
  the REST API: without a scope it can change settings there if its owner may, as Viewer it cannot.
- The scope choice exists only while rights management is on, so the text mentions scopes only then.
- Deleting the key ends the access at once. Keys have no expiry.

## Wave: DESIGN / The connect text

One text, one Copy button. The address is the one the person's browser is using, so it is known to work from their computer; in the desktop app it is the address of its backend.

**Lighthouse with sign-in**

```text
Connect yourself to my Lighthouse.

1. Add this remote MCP server to your settings, for all my projects:
     name:     lighthouse
     address:  https://lighthouse.example.com/mcp  (HTTP)
     header:   X-Api-Key: YOUR_KEY
2. I need a Lighthouse API key. Guide me: I create it with "New API Key" on
     https://lighthouse.example.com/settings/access/api-keys
   It needs no scope; you can then do what I can do. If I want to limit you, I add the
   role "Viewer" for each place you may read.
3. Do not ask me to paste the key into this chat. Give me the finished command or settings
   entry with YOUR_KEY in it, and I put the key in myself.
4. Tell me if I have to restart you. Then show me what I can see in Lighthouse.
```

**Lighthouse without sign-in**

```text
Connect yourself to my Lighthouse.

1. Add this remote MCP server to your settings, for all my projects:
     name:     lighthouse
     address:  http://lighthouse.example.com:5169/mcp  (HTTP)
   It needs no key and no sign-in.
2. Tell me if I have to restart you. Then show me what I can see in Lighthouse.
```

**The desktop app**: the text without sign-in, with the current port, and this before the last step:

```text
2. The port changes every time the Lighthouse app starts. When you cannot connect, read
   "lighthouseUrl" in this file, change the address in your settings and try again:
     Windows  %APPDATA%\Lighthouse\standalone.lock.json
     macOS    ~/Library/Application Support/Lighthouse/standalone.lock.json
     Linux    ~/.config/Lighthouse/standalone.lock.json
   No such file means that the app is not running.
```

In a later chat the assistant no longer has this text, so the person pastes it again. From Epic B on the skill can say it, as long as the assistant keeps the skill while it is not connected.

### Can an assistant send the key? (read on 2026-12-28, not tried)

| Assistant | Its own documentation | Command that follows from it |
|---|---|---|
| Claude Code | `--header "X-API-Key: …"` on `claude mcp add` (example uses the older SSE transport; the HTTP example uses `--header` with another header) | `claude mcp add --scope user --transport http lighthouse <address>/mcp --header "X-Api-Key: YOUR_KEY"` |
| OpenCode | `--header 'NAME=value'` on `opencode mcp add … --url …` | `opencode mcp add lighthouse --global --url <address>/mcp --header 'X-Api-Key=YOUR_KEY'` |
| VS Code | `code --add-mcp` takes the server's configuration as JSON, and an HTTP server's configuration has `headers`; no example shows both together | `code --add-mcp '{"name":"lighthouse","type":"http","url":"<address>/mcp","headers":{"X-Api-Key":"YOUR_KEY"}}'` |

These commands go into the documentation as examples, not into the text or the app: any assistant that speaks MCP over HTTP and can send a header may connect.

## Wave: DESIGN / The nine tools

The caller names a unit; the level is only needed when two units share the name. Every answer carries the unit's name, its level and number (GraphQL asks for both), the day it is for and a link.
Links are complete addresses: `Lighthouse:BaseUrl` when set, otherwise the address the request came to.

| Tool (module) | Answered by today | Missing, to be added there | Limits |
|---|---|---|---|
| **Find** (Work Items) | `IUnitDirectory`, `IOrganisationStructureQuery`, readable ids from Access | `IUnitLookup` in Organisation set-up: one, several with candidates, or none. `ItemSearch` in Work Items: by reference or part of the name | 20 candidates |
| **Unit today** (Flow metrics) | `ItemListReader.InProgressOn`, `ISleRisk`, `ProcessBehaviourReader.Chart`, `BlockedSince` and staleness on `FlowItem` | `BlockedDays` (whole days, as the web counts), `SignalRuns` (which signal, since when, how many working days in a row), the reason an item is stale as a value | 100 items, those needing attention first, with the total |
| **Unit details** (Flow metrics) | `IUnitMetrics`, `ProcessBehaviourReader.ItemsBehind`, `ItemListReader.Closed` | One `MetricQuestion` that maps a metric and a period to the existing reads | One metric, 366 days, 100 items; no value per day |
| **Item details** (Work Items) | Transitions, `IFeatureWorkReader.ChildrenOf` | `ItemDetails`: history, age, child items; children the caller may not read are counted, not named | 50 state changes, 100 children |
| **Forecast** (Promises) | `IItemForecastReader`, `DeliveryContentsReader`, `DeliveryMetricValuesProjector`, `IForecastService` | `ManualForecasts` of Story #6964 published in Forecasting's `Contracts`; `DeliveryLookup` by name | 50, 70, 85 and 95 percent |
| **Refinement** (Refinement) | `IRefinementViewQuery`, `ISizingLogQuery` | Open questions as a list of their own | 100 items, with the total |
| **Vote, Comment, Take back** (Refinement) | `ISizingLogCommands`, `VoterIdentityResolver` | `RefinementContributions`: what `RefinementVotesController` does around the command today moves into `Application`, so both use it. The log says that the vote came from an assistant | One item per call |

- Forecast lives in Promises because Promises may depend on Forecasting and not the other way round. Find lives in Work Items for the same reason.
- SLE Risk, a forecast for a number of items or a date, and refinement with its votes exist on the leaf level only. The tool says so instead of leaving it out.
- "Working days in a row" skips blackout days only (D46). The daily-flow skill always skips weekends today; Epic B adapts it.
- With sign-in off, the three writes answer that voting needs sign-in and point to the web app (D45). Reading refinement works.
- The three writes are marked as writing and ask, in their description, for the person's OK on each item. A missing right is named.

## Wave: DESIGN / Looks (sketches; reviewed at the start of DELIVER)

**1. The switch, on Settings → Access → API Keys, for System Admins.** Reuses `BehaviourSettingsSection` with its loading and failure looks.

```text
 Assistants
 [ on  ]  Let assistants connect to Lighthouse
          While this is on, people can ask Lighthouse through their own assistant, with an API key.
          Connect your assistant →
```

With sign-in off the sentence ends "… Anyone who can reach this Lighthouse can do so, without a key." The link is shown to everyone while MCP is on.

**2. "Connect your assistant", a page of its own.** Opened by an icon beside Documentation, shown only while MCP is on, also in the mobile drawer.

```text
 Connect your assistant                         Loading:         the title and one spinner
 Copy this and paste it into your assistant.    Could not load:  /!\ Could not load how to connect. Reload the page to try again.
 ┌───────────────────────────────────────┐      MCP is off:      (i) Assistants are switched off on this Lighthouse.
 │ Connect yourself to my Lighthouse. …  │
 └───────────────────────────────────────┘
 [ Copy ]                                                             Hide the icon in the header
```

With sign-in off, one more line stands above the text: "Anyone who can reach this Lighthouse can connect, without a key." (D26)

"Hide the icon in the header" is kept in this browser, as other display choices are, and turns into "Show the icon in the header". The page stays reachable through the link on
the API Keys tab. While the switch's state is loading or could not be loaded, there is no icon.

## Wave: DESIGN / What Lighthouse cannot prevent

| Case | What limits it |
|---|---|
| The key lies readable in the assistant's settings file | The person can limit it to Viewer, and delete it at any time |
| Text in an item's title tells the assistant what to do | Titles come as values in named fields; the tools change nothing but votes and comments |
| The assistant votes without asking | The tool asks for an OK, but the server cannot know whether the person agreed. The log names the assistant |

## Wave: DESIGN / Reuse

| Candidate | Decision | Reason |
|---|---|---|
| `OptionalFeature`, `BehaviourSettingsSection`, `useBehaviourSettings` | REUSE for the switch | On or off is all it holds. A table like `EveryoneSignedInSetting` is not needed |
| `ApiKeyAuthenticationHandler`, `ApiKeyCheck`, scopes | REUSE | `/mcp` demands this scheme |
| `BlockedModeRefusal` | REUSE | Same sentence |
| `ItemListReader`, `ProcessBehaviourReader`, `IUnitMetrics`, `ISleRisk` | REUSE | Built for any unit |
| `RefinementVotesController`, `ForecastController` | MOVE the rules into `Application` first, behaviour-free | Otherwise a rule exists twice |
| `IUnitLookup`, `UnitToday`, `SignalRuns`, `ItemSearch`, `ItemDetails`, `RefinementContributions` | CREATE_NEW | Nothing answers these today |

## Wave: DESIGN / Context map (updated in the slice that ships it)

- ADR-270: a new open host beside the public HTTP API, `MCP endpoint → assistants`; `Adapters/Mcp` as a folder name; edges Work Items, Promises and Refinement → Access
  (`Contracts`) for the units a caller may read. Glossary: **Assistant** (Access), **Signal run** (Flow metrics).
- `ARCHITECTURE.md`: §4 the second open host, §10 one sign-in scheme fewer, the ADR index. ADR-271: one line for the connect page.
- Domain events: none.

## Wave: DESIGN / Slices

Eight slices, so two nwdes features. The Epic ships when both are done.

| Slice | Delivers | Rigor |
|---|---|---|
| **A1** (skeleton) | An admin switches MCP on, and an assistant finds the units and items its person may read: with an API key, or without one where sign-in is off | `thorough` |
| **A2** | "Connect your assistant" gives the right text for each of the three cases | `standard` |
| **A3** | REST no longer accepts a token of the identity provider | `thorough` |
| **B1** | "How are we doing, what needs attention?" | `thorough` |
| **B2** | "Tell me more" about a unit or an item | `standard` |
| **B3** | "When will it be done?" | `standard` |
| **B4** | "Are we ready for refinement?" | `standard` |
| **B5** | Vote, comment and take back, after the person's OK | `thorough` |

A3 depends on nothing and can go first. Behaviour-free commits before their slice: B3 `ManualForecasts`, unless Story #6964 has shipped; B5 `RefinementContributions`.

## Wave: DESIGN / Tests

- Scenarios start at the application service. **One** host test proves the wire of `/mcp`: 404 while off (also without a key), 401 without a key, units with a key.
- `SignalRun` and `BlockedDays` get generated inputs: up to 400 days, 0 to 3 signals per day, random blackout days. The connect text is a pure function with one test per case.
- New rows in existing architecture rules, no new rule file: the module edges above; only `Adapters/Mcp` and `Platform/Host` name the MCP library; a tool reaches a unit only
  through `IUnitLookup`.
- One end-to-end test: the connect page shows the text while MCP is on.

### Slow tests in the area (backend CI run 52336719056, frontend CI run 52332002911, 2026-12-28)

| Slice | Test class or file | Tests | Time | Plan |
|---|---|---|---|---|
| A3 | `JwtBearerAuthIntegrationTest` (host) | 5 | 1.6 s | Delete with the bearer; one row "a bearer is 401" stays |
| A3 | `JwtBearerStandaloneGateTest` (host) | 1 | 0.02 s | Delete |
| B5 | `Refinement.Slice11CastAVoteTest` (host) | 29 | 20.5 s | Service port, on `RefinementContributions` |
| B5 | `Refinement.Slice16TakeBackTest`, `…WithAnAccountTest` (host) | 12 | 9.4 s | Service port |
| B5 | `Refinement.Slice17ClientVotesTest`, `…WithAnApiKeyTest` (host) | 12 | 9.1 s | Service port; one row for the header stays |
| B5 | `Refinement.Slice15VotesWithAnAccountTest` (host) | 8 | 5.5 s | Service port |
| B4 | `Refinement.Slice13ReadinessTest` (host) | 44 | 32.9 s | Only the rows that read votes and readiness, in a test lane beside B3 |
| B3 | The forecast classes listed in Story #6964 | | | Move there, or here if B3 comes first |
| A2 | `Header.test.tsx` | 13 | 0.8 s | One row for the icon |

## Wave: DESIGN / To try in A1, with real assistants

- The three commands above, and that the assistant follows the text without help.
- That none of them sends an `Origin` header (X9).
- What an assistant does with a wrong key. Lighthouse answers unknown addresses with its web page, so an assistant that looks for a browser sign-in after a 401 could read
  that page as the answer. If it does, `/.well-known/oauth-*` answers 404.
- The docs say that Claude Desktop still needs the old bundle for a Lighthouse that the internet cannot reach, the desktop app included.
- In the Helm chart, `mcp.enabled: true` sends `/mcp` to the old package. Whoever runs it switches it off to use the built-in one; the release notes say so.

## Wave: DESIGN / What A3 touches besides the server

`chart/templates/configmap.yaml`, `mcp.yaml` and `ingress.yaml` (with the OAuth metadata route), the chart's values, README and tests, `docs/Installation/kubernetes.md`, the
key of the rate limit in `Program.cs`, and the two guard lists that name the bearer's test fixtures.

## Wave: DESIGN / Independent review (2026-12-28)

Conditionally approved; its ten findings are worked in above. It confirmed in the code that a Viewer key may vote, that a key's scopes hold on every address, and that the
switch's row is read on every request. While rights management is off, any signed-in person may use the switch, like every System Admin setting there.

## Wave: DESIGN / Questions for the maintainer

None open. Epic C (#6835) is empty and the maintainer removes it. API keys stay without an expiry until someone asks.

## Wave: DESIGN / Before DELIVER

DEVOPS (the usage-data question; no migration for the switch, start-up adds its row), then the two sketches, the rigor per slice, and nwdes facts per feature.
Checked so far: documentation and code by reading. No build, no test, no assistant against a server.

# DEVOPS (2026-12-28, Epic A)

Little platform risk: no new workload, no new outside call, no migration. MCP runs inside the server and is off by default.

## Wave: DEVOPS / Usage data

| Question | Event | Why this one |
|---|---|---|
| Do people connect an assistant? | New, name only: `AssistantConnectTextCopied` = 37 (next number at delivery). Slice A2 | The closest sign that somebody connects. It carries nothing: not the address, not whether sign-in is on |
| Do System Admins let assistants in? | The existing event for a switched setting, with one more fixed word, `Assistants`, for the setting. Slice A1 | The event exists and says on or off already |
| Which tools are used? | None | Usage data needs a yes from a person in their browser. An assistant's request has no such answer, and asking through the assistant is more than this needs |

The slice that adds an event also lists it in `docs/settings/usagedata.md`. There, "A setting was switched" gets Access → API Keys and `Assistants`, and the count of
events in the text goes up by one.

## Wave: DEVOPS / Helm chart

| Case | What happens | Slice |
|---|---|---|
| `mcp.enabled: false` (default) | `/mcp` reaches Lighthouse, so the built-in MCP works once a System Admin switches it on | nothing to do |
| `mcp.enabled: true` | The ingress still sends `/mcp` to the old package. It keeps working with an API key; the built-in one is out of reach. `values.yaml` and `docs/Installation/kubernetes.md` say so | A1 |
| `mcp.auth.mode: oauth` | Ends with the bearer. The chart refuses it with a sentence that names `apikey` and the built-in MCP, so an update fails before it changes anything | A3 |
| `oidc.audience` | Only the bearer used it. Removed with it; a value that is still set is ignored | A3 |

The old workload leaves the chart with Epic E (#7007).

## Wave: DEVOPS / Updating and going back

- **After an update** nothing changes until a System Admin switches MCP on. The switch's row is added at start-up.
- **Going back to an older version:** `/mcp` is gone and assistants cannot connect. No data is lost, API keys stay. The older version accepts tokens of
  the identity provider on REST again, so whoever goes back sets an audience.
- **Several replicas:** nothing is kept in memory between two requests, so any replica answers.
- **Release notes for A3** say who is affected: the old MCP HTTP package in OAuth mode, and scripts that send a token of the identity provider. Both change to an API key.
- **Checks in the pipeline:** the existing ones, plus chart unit tests for the refused OAuth mode.

# LIGHT DESIGNS (2026-12-28, to be revisited after Epic A)

Direction only. Everything here comes from reading code and documentation on 2026-12-28; nothing was built or tried with an assistant.

## #6834: skills served by the server

**Approach**

- **How:** `ModelContextProtocol.Extensions.Skills` 2.5.0 (Apache-2.0) on the same `/mcp`, behind the same switch and key. It serves every folder that holds a `SKILL.md`.
  It works without sessions, as Epic A does. Its whole API is marked experimental and it needs exactly the same version of the main library, so both are updated together and
  only `Platform/Host` names it.
- **Where the text lives:** a `skills/` folder in this repository, copied into the build. A skill then always matches the version it came with. A test refuses a broken folder, as
  the old packages' build does today.
- **Address:** one text for every instance. The skill takes the address from the link in any tool answer. An address written into the text would make a different skill per
  instance. This reads promise B-P1 ("names this instance's address") as "leads to this instance".
- **GraphQL fallback:** `POST <address>/api/graphql` with header `X-Api-Key`. The person sets `LIGHTHOUSE_API_KEY` in their own environment; the skill's command says
  `$LIGHTHOUSE_API_KEY` and never asks for the value. With sign-in off there is no key. The schema cannot be asked for over the network, so the skill carries its
  queries, and a test checks them against `schema.graphql`.
- **What the fallback reaches today:** reports, and most charts and tiles of the Metrics tab. **Not** Deliveries, a forecast by hand or the backtest: those arrive with #6961 and #6964.
- **Desktop app:** the skill says where the port is found, as the connect text does. A served skill may be gone while the connection is down, so the sure way back is to paste the connect text again.
- **Assistant without served skills:** the tools work anyway. The same folders are offered as zips with each release, and the docs say how to add one. Documented support today:
  Claude Code, Claude's own chats through a connector, OpenCode, and VS Code only with the Copilot harness. Some need a setting or an organisation's consent first.

| Skill | Keeps | Loses | Changes |
|---|---|---|---|
| `lighthouse` | flow advice, "quote the numbers, use the instance's words" | installing, connecting, CLI, the tool list, older versions | gains the fallback and the desktop-app hint |
| `lighthouse-daily-flow-review` | order of the talk, questions instead of verdicts | its five reads and its own counting | reads Unit today, Unit details for percentiles; only blackout days are skipped, not weekends |
| `lighthouse-refinement` | coaching, asking before each vote | the voter's name | uses Refinement, Vote, Comment, Take back |
| `lighthouse-reports` | layout and rounding rules | its report tools | no tool: reads through GraphQL |

**Needs from Epic A, not there yet:** links in the answers must be complete addresses (`Lighthouse:BaseUrl` when set, otherwise the address the request came to). Find must also
return the unit's level and number, because GraphQL asks for both.

**Open questions**

- Fallback for an assistant that may not use the web or a terminal? *Recommendation:* the skill says what is missing and gives the link to the page; no extra tool.
- Test the skills' behaviour? *Recommendation:* keep the existing cases and run them by hand; their fake REST server has to be replaced.

**What would change this:** the library breaks or is dropped (then only the zips); people use the fallback often (then a tool for reports, which needs no second key).

## #6836: set Lighthouse up with your assistant

**Approach**

- **Tools over the existing services of Organisation set-up:** read the set-up (levels, units, connections, mapping), check a planned unit against the tracker, create, change, delete,
  refresh, edit blackout days. They use `ILevelAdministration`, `IUnitLifecycle`, `IUnitSettings`, `IConnectionMappingAdministration`, `ILevelDefaultsAdministration` and
  the blackout services. Prefer few tools that take a unit and its level; no tool per setting.
- **Rights:** exactly the web's. Levels, connections, mapping and blackout days: System Admin. Create a unit: the right to create one. Change or refresh: write rights on the unit.
  Delete a unit: the right to delete it. Licence limits hold too.
- **One OK for the plan:** the skill makes the assistant show the plan first. Creating never overwrites anything, so one OK covers all creates.
- **A separate OK for change and delete:** these are separate tools, marked as destructive, so an assistant can ask per call. The server cannot see that OK; the texts say so.
  Newer assistants also let a tool answer "ask the person first", without a session. Use that for change and delete where the assistant supports it.
  It is still the assistant's word, no proof. The rights check stays the real protection.
- **Secrets:** the assistant never creates or changes a connection's credentials. It gives the link to the connection page, the person enters them there, and the assistant goes on once the connection exists.
- **Conflicts:** reading returns the version, and change or delete must send it back. On a mismatch nothing is saved, and the assistant reads again and shows the difference.
- **Refresh** queues the refresh and says so; a second call does not wait for it.

**Needs from Epic A, not there yet**

- The connect text allows a Viewer key. That cannot set anything up, so the skill has to explain which key is needed. No change to Epic A.
- Rights, licence limits and some creation rules sit on the web's controllers, not in the services. Epic A solves this for votes only (X10). Build that check so that other tools can use it.
- Unit settings are saved from the web's own form object, and its version is **optional**. Tools need an application-level request with a required version. Blackout days have no version check at all.

**Open questions**

- Include connections? *Recommendation:* read and link only.
- Delete in the first version? *Recommendation:* leave it out and link to the page; the web does it. This would shorten D13, so the maintainer decides.
- Blackout days without a version check? *Recommendation:* add the check in the service, so the web gains it too.

**What would change this:** #6966 moves these rules out of the controllers first (then the tools become thin, so that order is better); assistants do not ask before destructive tools (then change shrinks as well).

## #7007: retire the CLI, the old MCP packages and REST

**Approach: two removals, each announced on its own**

| Step | What | Blocked by |
|---|---|---|
| 1. Notice | npm deprecation, README, a start-up line in a last clients release, docs, release notes | #6749 and #6834 shipped. Not #6836 |
| 2. Freeze | security fixes only | step 1 |
| 3. Clients end | npm packages, container image, MCPB bundle and installers get no further versions. The chart loses the workload, its route and `mcp.*` | the announced time |
| 4. REST notice | which addresses go, which stay, with GraphQL examples | GraphQL covers what scripts use |
| 5. REST ends (#6969) | routes and the OpenAPI check | step 3, all Stories of #6959, and #6988 |

- **Where #6959 stands:** foundation and reports are closed, flow metrics is active, and #6988 and every other module are not started. So step 5 is far away and must not hold back steps 1 to 3.
- **Stays on HTTP:** sign-in and OAuth callbacks, file transfers, health checks, live updates.
- **The chart:** while `mcp.enabled` is on, `/mcp` leads to the old workload and hides the new one. Step 3 ends that; the release notes have to say that the value is gone.

**What nothing covers afterwards**

| Lost | Way out |
|---|---|
| Reports | GraphQL, through the skill |
| Backtest, Delivery history, blocked count and percentiles over time as tools | the web; GraphQL where the module has moved |
| Refresh, blackout days, creating and changing units | the web until #6836 |
| Claude Desktop with a Lighthouse that is not reachable from the internet, the desktop app included | **none:** its connectors call from Anthropic's servers, and only the MCPB bundle runs locally. Claude Code works |
| Scripts, and self-signed certificates (`--insecure`) | scripts move to GraphQL; the certificate has to be trusted on the computer |

**Announcements:** the notice, the end of the clients (with the chart value), the REST notice, the end of REST. Each one is a release note plus the docs pages on AI, API versioning, API keys, Kubernetes and authentication.

**Needs from Epic A, not there yet:** its docs should already say that Claude Desktop with an internal Lighthouse still needs the old bundle, and that `mcp.enabled` must be off to use the new `/mcp`.

**Open questions**

- Accept the loss for Claude Desktop? *Recommendation:* yes, said openly in the notice; look again if people object.
- Is GraphQL a stable contract once REST is gone? The docs say today that it may change with any release. *Recommendation:* promise that a field is deprecated for a while before it goes, from step 4 on.
- How long between notice and end (Q14)? *Recommendation:* decide when this Epic starts.

**What would change this:** many people on Claude Desktop with an internal Lighthouse (then the bundle stays as a thin bridge to `/mcp`); scripts that need what GraphQL does not have.
