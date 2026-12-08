# Recommendation — epic-6749-connect-llm (revision 1, after peer review round 1)

Verdict: move MCP to the Lighthouse server itself, with an admin toggle on the server. Each user connects with an API key [new] that the UI mints into a copied command. It scores 4.30 of 5. Runner-up: the same MCP on the server, with browser sign-in and Lighthouse issuing its own tokens [new] (4.05). The margin is thin and flips if declarative agents [new] in Microsoft 365 Copilot are the required Copilot surface (see Dissenting case). Scores and reasons: `taste-evaluation.md`; options: `options-raw.md`; evidence: `competitive-research.md`.

Evidence status: the Copilot Studio [new] page and the Microsoft 365 Copilot plugin authentication page [new] on Microsoft Learn were fetched in full on 2026-12-08, as was GitLab's in-instance MCP page. Other products and the MCP authorization spec come from search summaries, not read in full; the spec's audience rule is therefore unverified at source. Jev not used (refused in this environment).

## Top 3

### MCP on the Lighthouse server itself, toggled on/off by admins, with a UI-minted API key [new] — Score 4.30
**Why it scores well**: One HTTPS MCP endpoint [new] at the instance URL serves every remote host. Copilot Studio takes an API key in a named header ("The user of the agent provides the API key", Microsoft Learn), so `X-Api-Key` works with keys Lighthouse already issues. Claude Code [new], GitHub Copilot [new] and OpenCode [new] take a URL plus a header in one command. Nothing to install or host. Tools and skills ship with the server, so MCP is always in sync with the version. Fastest at run time (in-process, no package download).
**Core trade-off**: Tools move from TypeScript to C#; the .NET MCP SDK [new] has no first-party Skills extension [new], so serving skills needs our own `skills/list`/`skills/get` or a preview package. While the stdio package [new] and MCPB bundle [new] stay, two tool implementations exist and can drift. Microsoft 365 Copilot declarative agents do not take an API key for MCP, so for them the bearer [new] path stays, now only with an audience [new] configured.
**Key risk**: (1) Lighthouse stores only a hash of each API key, so the UI cannot show an existing key: it mints a new key at copy time and shows it once. That means one key per connect, a plain-text key in shell history and assistant config, and keys to revoke. (2) Unverified: that Copilot Studio keeps one key per end user in practice, and not one maker key for all users (which would break RBAC per person). (3) Microsoft Copilot runs in Microsoft's cloud, so the instance must be reachable from the internet over HTTPS; this holds for every option that lets Copilot call Lighthouse live.
**Hire criteria**: Choose it when the first customers who use Microsoft Copilot can use Copilot Studio, or can register one Entra [new] app for declarative agents.

### The same MCP on the server, with browser sign-in and Lighthouse issuing its own tokens [new] — Score 4.05
**Why it scores well**: The user pastes only the URL; a browser opens on the Lighthouse login; no key to copy, store or revoke. Copilot Studio "dynamic discovery" and declarative-agent dynamic client registration [new] work with no Entra app per customer. The REST API's IdP bearer scheme can be removed: only tokens Lighthouse issued for its own audience remain.
**Core trade-off**: Lighthouse must run an OAuth authorization server [new] (metadata, client registration, consent, tokens, refresh) in a product that also ships as the Standalone desktop build [new].
**Key risk**: Build effort and security surface of an in-product authorization server.
**Hire criteria**: Choose it when declarative agents are the required Copilot surface and customers will not register an Entra app.

### A Microsoft 365 app with an API plugin built from the Lighthouse OpenAPI document [new] — Score 3.25
**Why it scores well**: Reaches Copilot with no MCP change: an API plugin takes an API key.
**Core trade-off**: Copilot only; the other assistants keep today's Clients packages [new]; an admin must upload the app before any user starts.
**Key risk**: Two carriers to keep in step with each server version.
**Hire criteria**: Choose it if only Copilot matters and the MCP move is postponed.

## Recommended option
MCP on the Lighthouse server itself, toggled on/off on the server by admins, with a UI-minted API key [new]. Derivation: OUT-3 (Copilot stakeholder cannot connect, score 17) is met for Copilot Studio with an existing credential type; OUT-1/OUT-2 by one copied command and no install; OUT-5 by construction once the stdio package is retired; OUT-4 by making the audience mandatory for any bearer. It leads under all three weight sets (margin 0.25-0.28).

How it answers the six questions:
- (a) Microsoft Copilot: Copilot Studio → server URL `<instance>/mcp`, API key in header `X-Api-Key`. Microsoft 365 Copilot declarative agents → Entra SSO or OAuth with the customer's Entra app; Lighthouse accepts that bearer only with a configured audience. Both need the instance reachable from the internet.
- (b) Claude Code, GitHub Copilot, OpenCode: the UI mints a key and shows one connect command [new] per host with the URL and that key (a prompt to copy paste to connect to it).
- (c) Standalone desktop build: the same endpoint on the local port; the UI writes the port the running app uses; no key, because sign-in is off. Cloud assistants cannot reach a local port; only local assistants can. DESIGN must check what else on the machine can call an unauthenticated local port (origin checks).
- (d) Sign-in and bearer: API key per user first. Keep a bearer only for declarative agents, accept it only when an audience is configured, and reject tokens for other applications. This closes the security-review finding and matches the MCP authorization spec's audience rule (unverified at source). If DISCUSS drops declarative agents from the first cut, the bearer scheme can be removed.
- (e) Clients packages: mcp-http [new] retired once the server endpoint ships; the stdio package and MCPB bundle kept for Claude Desktop, Cursor and older servers until a sunset condition DISCUSS sets, then replaceable by a generic mcp-remote bridge [new] (GitLab's pattern). The CLI stays as it is.
- (f) Setup skill [new] (#6747): served by the same endpoint with the other skills; the relevant functions exposed in the MCP (units, levels, connections) call the same application services as the UI, under RBAC. Which target hosts load served skills is host-reported (#6709), not re-verified here.

Upgrade path: the runner-up is this option plus an authorization server. DESIGN can keep that door open (Protected Resource Metadata [new] on the endpoint) without building it now.

Items DISCUSS/DESIGN must settle:
- which Copilot surface comes first (Copilot Studio or declarative agents);
- does Copilot Studio keep one API key per end user, or one per agent maker;
- bearer accepted on `/mcp` only, or also on the REST API;
- key minting at copy time: naming, expiry, revocation, one key per host or per user;
- serving the Skills extension in .NET; tool parity and the order in which tools move;
- sunset condition for the stdio package and MCPB bundle (two tool implementations until then);
- Standalone: exposure of an unauthenticated local port;
- the usage-data event (connected, skills fetched, setup finished — jobs.yaml A1, A2, A4); admin default (off).

## Dissenting case
The same MCP on the server, with browser sign-in and Lighthouse issuing its own tokens [new], is 0.25 behind. It wins when declarative agents in Microsoft 365 Copilot are the Copilot surface customers require: then the recommended option needs an Entra app per customer (four setup steps), which lowers its desirability, concept count and first-step simplicity; scored that way it falls to 3.85 against 4.05. With only the desirability drop it is still ahead by 0.15. Because the runner-up extends the recommended option, choosing the recommendation first does not close it off.

Lower: keeping today's Clients MCP and only adding a command page to the UI [new] 3.10 (Copilot still needs a hosted container); a synced Microsoft Graph connector that copies Lighthouse data [new] 2.85 (read-only, stale, no setup); a LetPeopleWork-run multi-tenant MCP service [new] 2.40 (third party in the data path).

## Decision for the DISCUSS wave
Proceed with MCP on the Lighthouse server itself, toggled on/off on the server by admins; each user connects with an API key [new] that the UI mints into a copied connect command [new]; the server serves the skills and the setup skill [new]; a bearer [new] stays only for Microsoft 365 Copilot declarative agents [new] and only with a configured audience [new]; assuming that Copilot Studio [new] with a per-user API key is acceptable to the first customers who use Microsoft Copilot, and that their instances are reachable from the internet.

## For the requester
Short answer: move MCP to the Lighthouse server itself. Admins toggle it on or off on the server. Each user copies one connect command [new] from the Lighthouse UI. The UI makes a new API key [new] for the user and puts it in the command.

- What you get: Copilot Studio [new] can connect. It accepts an API key in a header, and Lighthouse already has API keys. Claude Code [new], GitHub Copilot [new] and OpenCode [new] connect with one command. Nobody installs or hosts anything.
- Microsoft Copilot runs in the cloud. So the Lighthouse server must be reachable from the internet.
- The MCP is always in sync with the version, because it is part of the server. You can add custom calls, for example get team by name.
- The server serves the skills and the setup skill [new] (#6747). The setup tools use the same rules as the UI.
- Lighthouse keeps only a hash of each API key. So the UI cannot show an old key. It makes a new key each time a user copies the command.
- Microsoft 365 Copilot declarative agents [new] cannot use an API key. For them, Lighthouse keeps the bearer [new] sign-in, but only when an audience [new] is set. Lighthouse then refuses tokens for other applications. This answers the security review. If you do not need declarative agents now, you can remove the bearer sign-in.
- Standalone desktop build [new]: the same MCP runs on the local port. The UI shows the correct port. Microsoft Copilot cannot reach a local port. Only local assistants can.
- Clients packages [new]: mcp-http [new] stops. The stdio package [new] and the MCPB bundle [new] stay for some time for Claude Desktop and Cursor. Until they stop, the tools exist twice. The CLI does not change.
- Cost: we write the MCP tools again in C#. The .NET MCP kit has no ready skills support. We must add it.
- Runner-up: Lighthouse signs the assistant in through the browser and issues its own tokens [new]. No key to copy. It is better if customers must use declarative agents and will not register an Entra [new] app. We can add it later on top of the recommended option.

## DIVERGE-RESULT
verdict: PASS (peer review: round 1 REJECTED on text-only items — coined handles, [new] marks, key-minting fact; round 2 CONDITIONALLY_APPROVED, no blocking findings; ranking unchanged)
artifacts: job-analysis.md, competitive-research.md, options-raw.md, taste-evaluation.md, recommendation.md (folder: docs/feature/epic-6749-connect-llm/diverge/)
recommended: move MCP to the Lighthouse server itself, toggled on/off on the server by admins; each user connects with an API key [new] that the UI mints into a copied connect command [new]; skills and the setup skill [new] served from the server; bearer [new] kept only for Microsoft 365 Copilot declarative agents [new], only with a configured audience [new]; weighted 4.30 of 5
dissent: the same MCP on the server with browser sign-in and Lighthouse issuing its own tokens [new], 4.05; wins (4.05 vs 3.85) if declarative agents are the required Copilot surface and customers will not register an Entra [new] app
ranking: 1 MCP on the server with a UI-minted API key 4.30; 2 MCP on the server with browser sign-in and own tokens 4.05; 3 a Microsoft 365 app with an API plugin from the OpenAPI document [new] 3.25; 4 today's Clients MCP plus a UI command page [new] 3.10; 5 a synced Microsoft Graph connector copying Lighthouse data [new] 2.85; 6 a LetPeopleWork-run multi-tenant MCP service [new] 2.40; none removed by DVF
family read: the MCP endpoint on the server holds 0.37 of the restated mass; every MCP-carried option together holds 0.72; the set passes because the Graph-connector tail (0.15) is the one mechanism that differs from every head candidate
decision: Proceed with MCP on the Lighthouse server itself, toggled on/off by admins, each user connecting with an API key [new] the UI mints into a copied connect command [new], serving the skills and the setup skill [new]; bearer [new] only for declarative agents [new] and only with a configured audience [new]; assuming Copilot Studio [new] with a per-user API key is acceptable to the first customers who use Microsoft Copilot and their instances are reachable from the internet.

## Host correction (2026-12-08, after review)

The research said the .NET MCP SDK has no Skills support. That is wrong: the official package
`ModelContextProtocol.Extensions.Skills` is on NuGet (2.4.0, 2.4.1), beside `ModelContextProtocol.AspNetCore` 2.4.1.
Its APIs are experimental (`MCPEXP005`) and the extension text is still beta. The maintainer's decisions after this
wave (sign-in, deprecation of the Clients MCP and CLI) are in `docs/product/jobs.yaml`, under the job's note.
