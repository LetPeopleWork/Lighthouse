# Feature delta: epic-6749-connect-llm (DISCUSS)

ADO Epic #6749 "Connect your LLM to Lighthouse in one minute". Job:
`job-assistant-user-reach-lighthouse-from-the-assistant-i-already-use` (`docs/product/jobs.yaml`, VALIDATED at low
confidence). Predecessors: `diverge/` in this folder (recommendation, Host correction) and the maintainer decisions
M1-M6 in the job's note and in the DISCUSS dispatch of 2026-12-08.

Status: **DISCUSS closed for Epic A (#6749) on 2026-12-08**: maintainer decisions D1-D26 recorded, independent PO
review conditionally approved and its 12 findings applied. Epics B (#6834), C (#6835) and D (#6836) refresh their
values here when picked up. Nothing is agreed by the maintainer unless it is marked Confirmed. Jev: not used (`"jev": "unauthorized"`).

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
| A-P4 | Every tool answers only with what the signed-in user may see or do in the web. | Missing RBAC permission: the tool says which permission is missing, not "not found". |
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

### V-B: Your assistant knows Lighthouse, for your instance (Epic B)

Included: the four existing skills (E11) served over the MCP connection (M4), with the instance URL written in; they
change with the server version; the connect page says which hosts load served skills; deprecation notices for the
Clients MCP packages (stdio, MCPB, mcp-http) and the CLI (M3).
Excluded: rewriting the skills' content; a new skill (the setup skill is V-D).

| Id | Promise | Sad paths stated |
|---|---|---|
| B-P1 | After connecting, the assistant lists the Lighthouse skills without any install, and they name this instance's URL. | — |
| B-P2 | After a server upgrade the assistant gets the new skills on its next fetch. | — |
| B-P3 | A host that does not load served skills still gets the tools; the connect page tells the user how to add the skills by hand for that host. | Skills not supported by the host. |
| B-P4 | Users of the Clients MCP packages and the CLI see a deprecation notice that names the in-server MCP as the replacement. | Wording and timeline Open (Q4). |

### V-C: Connect without browser sign-in: API key and Standalone (Epic C)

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

## Epic split (Proposal, for the maintainer)

Each Epic ships alone and adds value alone; dependencies point one way only (A ← B, A ← C, A + B ← D). Slices run Epic by
Epic. Slice 1 of each is the walking skeleton through the real port.

| Epic | Value alone | Slices (≤5) | Depends on |
|---|---|---|---|
| A. Ask your Lighthouse from your assistant | Any user asks their instance live from their assistant, signed in as themselves, with nothing to install; and the bearer gap is closed | A1 skeleton: admin switch on → the one connect command (form sketched at DELIVER start) → browser sign-in → "list my Teams" answers under RBAC. A2 refusal ladder, one observable: every refusal names its reason — MCP off (A-P2), switched off ends sessions and an old token after off → on is refused (D24), refused or expired sign-in (A-P6), "sign in required" after sign-in turned on (D25), missing permission (A-P4), Blocked/Misconfigured (A-P9), bearer removed from the REST API and other-app token refused (D16, A-P7). A3 connect page with the one connect command (D17). A4 the user asks about their Teams' and Portfolios' flow and forecasts, by name, and gets answers matching the web. A5 the user asks about refinement and reports and gets answers matching the web. | — |
| B. Your assistant knows Lighthouse | Skills arrive with the connection, point at the instance, and follow the version; old packages are marked deprecated | B1 skeleton: one skill (`lighthouse`) served with the instance URL, listed by Claude Code. B2 all four skills; host-without-skills message. B3 deprecation notices for Clients MCP and CLI (Clients repo plus Lighthouse docs). | A |
| C. Connect with an API key, or to Standalone | Copilot Studio users and Standalone users can connect | C1 skeleton: Copilot Studio connects with a user's API key, answers under RBAC. C2 (if cheap) ready command with a new key. C3 Standalone command with the live local port. | A |
| D. Set Lighthouse up with your assistant | A new user gets a configured Lighthouse from a conversation | Before: improvement #6781. D1 skeleton: setup skill explains the instance and creates one Team after the user agrees. D2 Portfolios and levels. D3 connections and their mapping. D4 case 2, from another connection (Jira MCP). | A, B |

Why this cut: V-B without V-A has no connection to serve skills over, so B follows A; Standalone and API key are
alternative paths into the same endpoint, so they stay out of A's skeleton; D needs a served skill (B) and the
endpoint (A). Alternative (Proposed, not recommended): fold C into A when Copilot Studio is the first customer need,
because the Copilot case is "key" (#6736); A would then exceed 5 slices unless A5 moves out.

ADO (2026-12-08): A = Epic #6749 (title kept), B = Epic #6834, C = Epic #6835, D = Epic #6836, each linked Related to
#6749. No Stories yet: they are created when an Epic is picked up. Improvement Story #6717 set to Removed (D19).

Improvement items (M6, Confirmed, each its own item, never inside feature commits): #6781 before D; #6386/#6387 during
A4/A5/D per capability a tool needs; #6540 during D3 (and A if a tool reads one connection).

## Decisions

| Id | Title (≤8 words) | Status | Reason / owner |
|---|---|---|---|
| D1 | MCP runs inside the Lighthouse server | Confirmed (M1) | always the server's version; custom calls allowed |
| D2 | Browser sign-in is the default path | Confirmed (M2) | same method as the instance's web UI |
| D3 | API key is a second, chosen path | Confirmed (M2) | Copilot Studio; one-minute goal not required |
| D4 | Ready command with new key, if cheap | Confirmed as optional (M2) | DESIGN judges "cheap" |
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
| D15 | Lighthouse issues its own MCP tokens | Confirmed (maintainer, 2026-12-08) | browser sign-in through the instance's normal login, then a Lighthouse-issued token for `/mcp` (Q2); sign-in off and Standalone: no sign-in, as the web UI |
| D16 | Bearer removed from the REST API | Confirmed (maintainer, 2026-12-08) | browser = cookie, scripts = X-Api-Key, MCP = own tokens (Q1); announce for unknown bearer users |
| D17 | One copy-pasteable connect command | Confirmed (maintainer, 2026-12-08) | one command for every assistant, not one per host (Q3); exact form sketched at DELIVER start |
| D18 | Deprecation = notice, then freeze | Confirmed (maintainer, 2026-12-08) | notice in README, npm deprecate, start-up line; security fixes only; removal date later (Q4) |
| D19 | Improvement Story #6717 removed | Confirmed (maintainer, 2026-12-08) | Clients deprecated (Q6); host sets it Removed in ADO |
| D20 | Connect page in the user menu | Confirmed (maintainer, 2026-12-08) | "Connect your assistant", shown when MCP is on; ADR-271 note (Q10) |
| D21 | First tools: all four groups | Confirmed (maintainer, 2026-12-08) | Teams and Portfolios by name, flow metrics, forecasts, refinement and reports, across A4 and A5 (Q12) |
| D22 | API key expiry decided in Epic C | Confirmed (maintainer, 2026-12-08) | Q9 stays Open until Epic C |
| D23 | Copilot Studio key model: spike in C | Confirmed (maintainer, 2026-12-08) | short probe at Epic C's start; A and B do not depend on it (Q11) |
| D24 | Switching MCP off ends all sessions | Confirmed (maintainer, 2026-12-08) | every MCP token is revoked; after switch-on each user signs in again (V-A exploration finding 3) |
| D25 | Sign-in turned on: next call signs in | Confirmed (maintainer, 2026-12-08) | connected assistants are refused with "sign in required" until a browser sign-in (finding 5) |
| D26 | Sign-in off: the switch is the only control | Confirmed (maintainer, 2026-12-08) | same trust as the web UI on that instance; the connect page says anyone who reaches the server can use it (finding 6) |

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
7. Given the switch is on and the permission is present, when the permission is removed between two calls, then the second call is refused as missing permission (RefusedPerm), not as "not found" — status: Suggestion (matches A-P4). The model reads RBAC on every call — status: Open question (owner: DESIGN): is RBAC read per call, or cached with the token so a removal waits until expiry?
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
| ADR-270 update needed | **Yes**, in two steps. Epic A adds the adapter edge "MCP endpoint (in server) → assistants" and records that the REST API takes no IdP bearer (D16). Epic B (B3) marks the "Public HTTP API → Lighthouse-Clients (CLI, MCP)" edge deprecated (D18). `ARCHITECTURE.md` §4 changes with each. |

## DISCUSS checklist (`.claude/skills/feature-checklists/SKILL.md`)

| Item | Answer |
|---|---|
| RBAC impact | Yes: one new System Admin action (MCP switch, system scope); every tool runs under the caller's existing permissions through `IRbacAdministrationService`; the UI derives gating from `useRbac()`; no new role (D11, Confirmed). |
| Lighthouse-Clients CLI / MCP | Yes: D16 removes the IdP bearer from the REST API, which ends mcp-http's OAuth pass-through mode (mcp-http is deprecated, D18) and any script that uses a bearer: announce it in the release notes and docs. Both Clients MCP and CLI are deprecated (M3, D18); B3 ships the notice and needs a Clients release; #6717 removed (D19). |
| Website marketing surface | Yes: "Connect your assistant in a minute" is worth a page; it hot-links a connect-page screenshot from `docs/assets/` made at finalize. |
| Context map | Answered above: Access, Organisation set-up, Tracker integration plus read contexts; new MCP endpoint adapter; ending sessions on switch-off is an `McpSwitchedOff` event or a direct revoke (DESIGN, D24); switch under Access; ADR-270 and `ARCHITECTURE.md` §4 updated with A (adapter edge, bearer off REST) and B (Clients deprecated). |

## Self-check

- Each request sentence maps to a promise or a reason: toggle → A-P1/A-P2; copy-paste prompt → A-P3; serve skills → B-P1; Microsoft Copilot → C-P1 (Copilot Studio; declarative agents out by M5); in sync with version → OC-5/B-P2; custom calls → A-P5; setup skill and its functions → V-D; two use cases → D-P1, D-P3; bearer decision → A-P7 (D16).
- No benefit claimed beyond O8, O10. Example names (Dana, Sam, Phoenix) are Proposals.
