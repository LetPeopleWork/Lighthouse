# Competitive research — how comparable tools let users connect an assistant

Method: own WebSearch/WebFetch, 2026-12-08 (no nw-researcher dispatch; the host allowed either). Primary pages fetched are marked (F); the rest are search-result summaries (S) and are weaker. Prior art for served skills: lighthouse-clients `docs/feature/story-6709-skills-over-mcp/diverge/competitive-research.md` (not repeated here).

Verdict: (1) a self-managed product can put MCP inside the server with a one-line connect (GitLab, GA); (2) Microsoft Copilot Studio accepts an API key in a named header, so a per-user `X-Api-Key` works without OAuth; (3) Microsoft 365 Copilot declarative agents do NOT take an API key for MCP plugins: they need Entra SSO, OAuth 2.0 or DCR, and Entra has no DCR; (4) the MCP authorization spec requires a server to reject tokens not issued for itself; (5) cloud assistants cannot reach a localhost port, so Standalone only serves local hosts.

## 1. Microsoft (the key case)

| Product | Transport | Sign-in accepted | Admin step | Source |
|---|---|---|---|---|
| Microsoft Copilot Studio (agent tool, MCP onboarding wizard) | Streamable HTTP only; SSE dropped after Aug 2025 | None; **API key** (header or query, header name free → `X-Api-Key` fits); OAuth 2.0: dynamic discovery (DCR), dynamic, or manual (client id/secret, auth + token URL, callback URL added to the app registration) | Power Platform data policies govern MCP access; optional Agent 365 "bring your own MCP server" (preview) with admin approval in the M365 admin center | (F) https://learn.microsoft.com/microsoft-copilot-studio/mcp-add-existing-server-to-agent |
| Microsoft 365 Copilot declarative agent, MCP plugin | Remote MCP | Entra SSO: yes; DCR: yes; OAuth 2.0 auth code: yes; **API key: not supported for MCP plugins** (supported for API plugins from OpenAPI); anonymous: yes. `agentConnectors` in the app manifest is a different schema that has `ApiKeyPluginVault` | Auth config in the Enterprise token store, via Work IQ Dev Tools / Agents Toolkit / Teams developer portal | (F) https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/plugin-authentication |
| Entra SSO for plugins | — | Four steps: register an Entra app for the server, create auth config, update the app registration, add the token audience to the API. Prerequisite: the server uses Entra ID for access control | Entra admin | (S) https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/plugin-authentication-entra-sso |
| Entra + DCR | — | Entra publishes no RFC 7591 registration endpoint, so DCR is not available for an Entra-protected MCP server; the common workaround is an OAuth proxy that answers DCR with a pre-registered client | — | (S) https://learn.microsoft.com/en-us/microsoft-365/copilot/extensibility/plugin-authentication-dynamic-client-registration ; https://gofastmcp.com/v3/integrations/azure |
| Microsoft 365 Copilot connectors (non-obvious) | Synced: content ingested into the Graph index with ACLs; federated: MCP, early-access preview | App registration + admin consent for Graph permissions | M365 admin center | (S) https://learn.microsoft.com/microsoft-365-copilot/extensibility/overview-graph-connector |

Unverified: whether a Copilot Studio API-key connection holds one key per end user in practice or one maker key for everyone (the page says "The user of the agent provides the API key"). Every Microsoft cloud surface needs the Lighthouse instance reachable from the internet over HTTPS.

Lesson for Lighthouse: two Microsoft surfaces, two answers. Copilot Studio is reachable with an API key (whether it holds one key per user is unverified) once an HTTPS MCP endpoint exists at the instance. Declarative agents in M365 Copilot need an OAuth-family token, which means either the customer's IdP bearer (Entra, audience-bound) or Lighthouse issuing tokens itself.

## 2. Comparable tools: where MCP lives and how a user connects

| Product | Where MCP runs | How a user connects | Sign-in | Self-managed? | Source |
|---|---|---|---|---|---|
| GitLab | **Inside the GitLab instance**, `https://<host>/api/v4/mcp`; GA in 19.5 (beta before) | `claude mcp add -s user --transport http GitLab <url>` then `/mcp`; VS Code "MCP: Add Server" → HTTP; Claude Desktop via `npx -y mcp-remote <url>` | OAuth 2.0 DCR (token with `mcp` scope) or pre-registered OAuth app; fine-grained PAT; legacy PATs rejected (403) | Yes; **admin allows MCP per instance**; admins can turn off DCR | (F) https://docs.gitlab.com/user/model_context_protocol/mcp_server/ |
| GitHub | Hosted remote `api.githubcopilot.com/mcp`; local binary otherwise | One-click OAuth in VS Code; PAT as `Authorization: Bearer` header | OAuth default, PAT optional | **GHES gets no remote server**: install locally | (S) https://docs.github.com/en/copilot/how-tos/provide-context/use-mcp-in-your-ide/set-up-the-github-mcp-server |
| Atlassian Rovo MCP | Hosted remote `mcp.atlassian.com/v1/mcp` | Paste URL, OAuth in browser | OAuth 2.1 default; API tokens only when an org admin enables them, for non-interactive use | Cloud only | (S) https://developer.atlassian.com/cloud/rovo-mcp/guides/authentication-and-authorization/ |
| Linear | Hosted remote `mcp.linear.app/mcp` | `claude mcp add --transport http linear-server <url>` then `/mcp`; headless `claude -p` cannot finish OAuth | OAuth 2.1 + DCR; API key header as fallback | Cloud only | (S) https://linear.app/docs/mcp |
| Sentry | Hosted `mcp.sentry.dev/mcp` for sentry.io; **self-hosted Sentry must run the stdio package** with a token | Hosted: OAuth; self-hosted: `npx @sentry/mcp-server --access-token --host` | OAuth (hosted); user token with `Sentry-Bearer` scheme; plain `Bearer` reserved for MCP OAuth tokens | Two-tier — same split as Lighthouse today | (S) https://docs.sentry.io/product/sentry-mcp |
| Notion | Hosted `mcp.notion.com/mcp` | Paste URL / `claude mcp add`, OAuth with PKCE | OAuth only | Cloud only | (S) https://developers.notion.com/guides/mcp/get-started-with-mcp |
| Grafana | Grafana Cloud hosted MCP (OAuth 2.1); **self-managed Grafana uses a separate OSS server** with service-account tokens | Two-tier | — | Two-tier | (S) https://grafana.com/docs/grafana-cloud/ai-tools/mcp-servers/ |

## 3. Hosts (who must be able to connect)

| Host | Remote HTTP | Credentials | Source |
|---|---|---|---|
| Claude Code | `claude mcp add --transport http <name> <url>` with `--header` | OAuth via `/mcp`, or header | GitLab, Linear pages above; lighthouse-clients mcp-http README |
| VS Code / GitHub Copilot | `.vscode/mcp.json` `"type": "http"` | OAuth or headers | GitLab page; mcp-http README |
| OpenCode | `type: "remote"`, `url`, `headers`; OAuth on by default (discovery + PKCE), `oauth: false` for header-only servers | OAuth or headers | (S) https://opencode.ai/docs/mcp-servers |
| Claude Desktop / Cursor | Claude Desktop via `mcp-remote` bridge or MCPB; Cursor `"type": "http"` | — | GitLab page |

## 4. Standard (constrains every in-server option)
MCP authorization (2025-06-18 and 2026-07-28 revisions, via search summaries and blogs, spec text not read directly): clients send the server's canonical URI as the RFC 8707 `resource`; **servers MUST validate that a token was issued for them (audience) and reject others**; servers MUST publish OAuth Protected Resource Metadata (RFC 9728); client registration prefers Client ID Metadata Documents, DCR as fallback. Sources (S): https://modelcontextprotocol.io/specification/2025-06-18/basic/authorization ; https://workos.com/blog/mcp-resource-indicators

Direct bearing on the Epic's bearer question (request.md, host-summary): if the server accepts IdP bearer tokens for MCP, audience-less acceptance breaks the MCP spec as well as the security review (O9).

## 5. Building blocks for an in-server MCP (.NET)
- Official MCP C# SDK v2.x (2026-07-28 spec), `AddMcpServer().WithHttpTransport()` + `app.MapMcp()`. (S) https://devblogs.microsoft.com/dotnet/announcing-v20-of-the-official-mcp-csharp-sdk/
- No first-party Skills extension in the C# SDK found; community `SkillsDotNet.Mcp` (0.2.0-preview) adds `.WithSkillsDirectory(...)`. (S) https://www.nuget.org/packages/SkillsDotNet.Mcp — so serving skills in-server means implementing `skills/list`/`skills/get` over resources ourselves or taking a preview dependency. Unverified beyond search results.

## 6. Non-obvious alternatives (different category, same job)
- **Push into Copilot's index** (Microsoft 365 Copilot synced connectors): Copilot answers from ingested Lighthouse items; no per-user connect at all. Read-only, snapshot-stale, ACLs must map to Entra.
- **An app package for Copilot over the existing public API** (declarative agent + API plugin from OpenAPI, API key supported): Copilot reaches Lighthouse with no MCP at all.
- **`mcp-remote` bridge** (GitLab's answer for Claude Desktop): a remote endpoint plus a generic local bridge replaces a product-specific stdio package.

## 7. What existing products assume
1. Cloud products put MCP behind their own OAuth (Atlassian, Linear, Notion, GitHub hosted) — assumes they are the authorization server.
2. Self-managed products split: either MCP is inside the instance with the instance as OAuth server (GitLab), or a separate local package with a token (GitHub GHES, Sentry self-hosted, Grafana self-managed). Lighthouse today is in the second group.
3. Microsoft assumes OAuth-family sign-in for M365 Copilot and tolerates API keys only in Copilot Studio.

Gate G2: 9 real products named with cited behaviour; non-obvious alternatives: Copilot synced connectors, Copilot API plugin, mcp-remote bridge; no generic market claims. PASS.
