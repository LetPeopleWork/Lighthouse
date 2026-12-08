# Options (raw, unevaluated) — epic-6749-connect-llm

## HMW
How might we let a person reach their own Lighthouse from the assistant they already use, Microsoft Copilot included, in about a minute, with a sign-in their admin and security review can explain?

## SCAMPER generation (stated probabilities per lens; stated estimates, not measurements; tail = ≤ 0.2)

| Lens | Candidates (stated probability) |
|---|---|
| S Substitute the local process | MCP endpoint inside the Lighthouse server, existing credentials (0.60); MCP endpoint inside the server with Lighthouse as its own OAuth server (0.25); MCP runs in the user's signed-in browser tab via an extension (0.15, tail) |
| C Combine connect + sign-in + setup | One server endpoint that carries tools, served skills and the setup skill (0.55); combine connect with the web login so the browser sign-in is the connect step (0.30); combine with a Teams bot (0.15, tail) |
| A Adapt from other domains | Remote OAuth endpoint with dynamic registration as GitLab/Linear do (0.55); docs page per host only (0.25); a hosted relay as Sentry/Grafana cloud tiers do (0.20, tail) |
| M Magnify the Copilot case | Copilot app package (declarative agent) over the public API (0.50); Copilot Studio template agent (0.35); push data into Copilot's index (0.15, tail) |
| P Put to other use (who else has the job) | Stakeholders who never open an assistant: Teams digest (0.40); email summary (0.35); Graph index push (0.25) |
| E Eliminate the server change | Keep the Clients MCP; the server UI only writes the connect command (0.60); skills that call `lh` instead of MCP (0.25); nothing beyond docs (0.15, tail) |
| R Reverse who calls whom | Lighthouse pushes to the assistant's index (0.45); Lighthouse embeds a chat using the customer's own model key (0.35); webhooks to an agent (0.20, tail) |

Crazy 8s supplements (own distribution): hosted relay run by LetPeopleWork (0.40); browser extension bridge (0.25); Teams bot (0.20, tail); QR/device-code pairing from the Lighthouse UI (0.15, tail).

## Curated 6

### Option 1: toggle it on/off on the server
**Core idea**: An admin turns MCP on in Lighthouse; a user copies one command or URL from the Lighthouse UI into their assistant; the UI mints a new API key for the user at copy time and puts it in the command (Lighthouse stores only a key hash, so an existing key cannot be shown).
**Key mechanism**: Streamable HTTP MCP endpoint at `<instance>/mcp` in the ASP.NET Core server (MCP C# SDK v2), behind the existing authentication and RBAC; tools are server-side "custom calls" (e.g. get team by name); skills and the setup skill served from the same endpoint.
**Key assumption**: Per-user API keys are acceptable to customers for Copilot Studio and coding assistants, and Copilot Studio keeps one key per end user (unverified); the instance is reachable from Microsoft's cloud over HTTPS; the IdP bearer path is kept only for Microsoft 365 Copilot declarative agents and only with a configured audience.
**SCAMPER origin**: S
**Closest competitor**: GitLab `/api/v4/mcp`
**name_origin**: user-words ("toggle it on/off on the server")
**stated_probability**: 0.60
- (a) Microsoft Copilot: Copilot Studio wizard → server URL `<instance>/mcp`, API key in header `X-Api-Key`. M365 Copilot declarative agent: API key not supported for MCP plugins, so Entra SSO or OAuth 2.0 with the customer's Entra app; Lighthouse accepts that bearer only when an audience is configured.
- (b) Claude Code / GitHub Copilot / OpenCode: UI shows `claude mcp add --transport http lighthouse <instance>/mcp --header "X-Api-Key: <key>"`, a `.vscode/mcp.json` block with `type: http` + headers, an OpenCode `remote` block with `headers` and `oauth: false`.
- (c) Standalone: the same endpoint on the local port; the UI writes the command with the port the running app uses; authentication off, so no key. Local hosts only: cloud assistants cannot reach localhost.
- (d) Sign-in / bearer: API key per user (exists today); bearer scheme stays, but only with a configured audience; tokens for other apps rejected (closes O9).
- (e) Clients packages: mcp-http retired; stdio and MCPB kept for Claude Desktop/Cursor and older servers during a transition, later replaceable by a generic `mcp-remote` bridge; tools re-implemented in C#, mcp-core frozen then removed.
- (f) Setup skill (#6747): served from the server through the Skills extension (own `skills/list`/`skills/get` or a preview .NET package); setup tools for units, levels, connections run in-process through the same application services as the UI.

### Option 2: In-server MCP with Lighthouse as OAuth server
**Core idea**: A user pastes only the instance URL into any assistant; a browser window opens on the Lighthouse login; after sign-in the assistant is connected.
**Key mechanism**: Same in-server endpoint as Option 1, plus Lighthouse acts as an OAuth 2.1 authorization server (Protected Resource Metadata, Client ID Metadata Documents/DCR, consent page) whose login is the existing web login (cookie, or the customer's OIDC). Tokens are Lighthouse-issued with audience = its own MCP resource.
**Key assumption**: Running an OAuth authorization server inside the product is acceptable to maintain and to security reviews; the instance is reachable from Microsoft's cloud over HTTPS for Copilot.
**SCAMPER origin**: S (also C)
**Closest competitor**: GitLab (DCR), Linear, Notion
**name_origin**: coined (this wave minted it)
**stated_probability**: 0.25
- (a) Microsoft Copilot: Copilot Studio OAuth "dynamic discovery"; M365 declarative agent with DCR (supported for MCP plugins). No Entra app per customer needed for the MCP itself, because Lighthouse is the authorization server.
- (b) Claude Code / GitHub Copilot / OpenCode: `claude mcp add --transport http lighthouse <instance>/mcp`, then `/mcp` sign-in; VS Code and OpenCode use OAuth by default. Headless runs fall back to an API key header.
- (c) Standalone: local endpoint; authentication off, so no authorization server step. Local hosts only.
- (d) Sign-in / bearer: the IdP bearer scheme on the API is removed; only Lighthouse-issued, audience-bound tokens and API keys are accepted.
- (e) Clients packages: as Option 1.
- (f) Setup skill: as Option 1.

### Option 3: Clients MCP kept, server writes the connect command
**Core idea**: Nothing moves; the Lighthouse UI shows a ready command for each host with the instance URL and a freshly minted key, installing today's Clients package.
**Key mechanism**: UI page generates `claude mcp add ... -- npx -y @letpeoplework/lighthouse-mcp-stdio` with `LIGHTHOUSE_URL`/`LIGHTHOUSE_API_KEY`, VS Code and OpenCode blocks, an MCPB link; skills come from #6709 built into the Clients server.
**Key assumption**: Copilot-first customers will host the mcp-http container on an HTTPS address.
**SCAMPER origin**: E
**Closest competitor**: Sentry self-hosted, Grafana self-managed
**name_origin**: coined (this wave minted it)
**stated_probability**: 0.60
- (a) Microsoft Copilot: through mcp-http that someone hosts; Copilot Studio API key → `X-Api-Key` pass-through (exists); M365 declarative agent → mcp-http OAuth pass-through of the IdP bearer.
- (b) Claude Code / GitHub Copilot / OpenCode: one generated command each; Node required.
- (c) Standalone: stdio already finds the lock file; command needs no URL.
- (d) Sign-in / bearer: unchanged; bearer kept for mcp-http pass-through and must become audience-bound.
- (e) Clients packages: all kept; version match by `FEATURE_REQUIRES_SERVER_NEWER_THAN` and the drift test.
- (f) Setup skill: added to the Clients `skills/` folder (#6709 path); setup tools added to mcp-core over the public API.
- Grouped variant: skills that call `lh` instead of MCP tools (E, 0.25) — same assumption (local install) and same cost profile (Clients repo only).

### Option 4: Hosted relay run by LetPeopleWork
**Core idea**: A user connects their assistant to one public LetPeopleWork MCP address, signs in there and registers their instance URL and key once.
**Key mechanism**: A multi-tenant service built from mcp-http, holding OAuth for assistants and per-user Lighthouse API keys, forwarding to customer instances.
**Key assumption**: Customers accept a third-party relay between their assistant and their instance, and their instance is reachable from the internet.
**SCAMPER origin**: A (also Crazy 8s)
**Closest competitor**: Grafana Cloud MCP, Sentry hosted MCP
**name_origin**: coined (this wave minted it)
**stated_probability**: 0.20
- (a) Microsoft Copilot: Copilot Studio OAuth dynamic discovery / M365 DCR against the relay.
- (b) Claude Code / GitHub Copilot / OpenCode: `claude mcp add --transport http lighthouse <relay-url>`, OAuth.
- (c) Standalone: not reachable by the relay; stays on stdio.
- (d) Sign-in / bearer: relay is the OAuth server; Lighthouse sees API keys only; bearer scheme removable.
- (e) Clients packages: mcp-http becomes the relay; stdio/MCPB kept.
- (f) Setup skill: served by the relay from the Clients `skills/`; setup tools over the public API.

### Option 5: Copilot app package over the public API
**Core idea**: An admin uploads one Lighthouse app to Microsoft 365; Copilot users find a Lighthouse agent there. Other assistants keep today's Clients MCP.
**Key mechanism**: Declarative agent with an API plugin generated from the Lighthouse OpenAPI document (API key supported for API plugins), plus agent instructions; a Copilot Studio custom connector from the same OpenAPI.
**Key assumption**: Copilot is the case that matters; the other hosts are served well enough today.
**SCAMPER origin**: M
**Closest competitor**: Microsoft 365 Copilot API plugins in general
**name_origin**: coined (this wave minted it)
**stated_probability**: 0.50
- (a) Microsoft Copilot: M365 declarative agent with API key (`X-Api-Key`) or Entra SSO; Copilot Studio custom connector with API key.
- (b) Claude Code / GitHub Copilot / OpenCode: unchanged (Clients MCP).
- (c) Standalone: Copilot cannot reach localhost; other hosts unchanged.
- (d) Sign-in / bearer: API key path needs no bearer; an Entra SSO variant keeps it audience-bound.
- (e) Clients packages: all kept; plus a new app package to version.
- (f) Setup skill: Copilot gets the guidance as agent instructions; others get it via Clients skills.

### Option 6: Lighthouse data pushed into Copilot's index
**Core idea**: Copilot answers questions about Teams, Portfolios and forecasts with no connect step for the user, because Lighthouse writes them into the Microsoft Graph index.
**Key mechanism**: A Microsoft 365 Copilot synced connector: a server job writes items (Team/Portfolio flow summary, forecast, Delivery) with ACLs mapped from Lighthouse RBAC to Entra groups.
**Key assumption**: Stakeholders' questions are read-only and answerable from a periodic snapshot.
**SCAMPER origin**: M (also R, P)
**Closest competitor**: Microsoft 365 Copilot connectors (ServiceNow, Jira connectors)
**name_origin**: coined (this wave minted it)
**stated_probability**: 0.15
- (a) Microsoft Copilot: answers from the index; admin registers an Entra app with Graph permissions and consents.
- (b) Claude Code / GitHub Copilot / OpenCode: unchanged.
- (c) Standalone: not applicable (no tenant sync from a desktop).
- (d) Sign-in / bearer: no inbound sign-in; outbound app-only token to Graph; bearer on the API removable.
- (e) Clients packages: all kept.
- (f) Setup skill: not served (read-only); stays in Clients.

## Diversity test

| Pair concern | Mechanism | User-behaviour assumption | Cost profile |
|---|---|---|---|
| 1 vs 2 | 2 adds an authorization server; 1 reuses keys | 1: user copies a key; 2: user signs in in a browser | 2 adds token issuance, consent, storage |
| 1/2 vs 3 | server endpoint vs local package | 3: user installs Node package; Copilot org hosts a container | 3: UI page only |
| 4 | third-party relay | customer trusts LetPeopleWork with traffic | new hosted service to run |
| 5 | non-MCP app package for one host | Copilot only matters | M365 packaging and review |
| 6 | ingestion, no live call | read-only snapshot questions | sync job + ACL mapping |

All six differ on at least two of three; 1 and 2 share the endpoint but differ in sign-in mechanism, user behaviour and cost. PASS.

## Head-clustering read (six stated values restated as one distribution)
Raw 0.60, 0.25, 0.60, 0.20, 0.50, 0.15 (sum 2.30) → restated 0.26, 0.11, 0.26, 0.09, 0.22, 0.07.
Each value is taken from the distribution named as the option's SCAMPER origin: Option 4 from A (0.20; it is 0.40 in the Crazy 8s distribution), Option 6 from M (0.15; it is 0.25 in P and 0.45 in R).
Mechanism families: endpoint inside the server (1, 2) 0.37; local package (3) 0.26; Copilot-specific (5, 6) 0.29; relay (4) 0.09. Drawn wider, every option that carries the answer over MCP (1-4) holds 0.72, so the sample does cluster on MCP as the carrier. The set passes the tail rule because Option 6 (ingestion into Copilot's index, no live call) differs in mechanism from every head candidate, whichever of its stated values is used. Option 4 is a tail only by its A-lens value.
Note: Option 1's user-words handle names the admin toggle, which Option 2 shares; the two are told apart by sign-in mechanism, not by handle.

## Eliminated in curation
- Browser-extension bridge, QR pairing: variants of "sign in through the browser", grouped under Option 2.
- Teams digest, email summary, webhooks: same push assumption as Option 6; Option 6 kept as the push representative because it reaches Copilot itself (the named key case).
- Embedded chat with the customer's model key: does not reach "the assistant I already use" (job statement); not curated.
- Docs page per host only: variant of Option 3 with no command generator.
- Copilot Studio template agent: variant of Option 5.
