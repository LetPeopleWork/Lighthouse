---
title: AI and Automation
layout: home
nav_order: 40
---

Lighthouse can be used directly from scripts, terminals, coding agents, and MCP-enabled AI clients. The `lighthouse-clients` packages give you a supported way to automate Lighthouse data access and expose Lighthouse capabilities to LLMs without having to build custom glue code first.

{: .important}
This area is evolving quickly. If you find a client setup that works well, or a gap in the examples below, please let us know in our [Slack community](https://join.slack.com/t/let-people-work/shared_invite/zt-38df4z4sy-iqJEo6S8kmIgIfsgsV0J1A).

{: .important}
**The CLI and the MCP packages (stdio and HTTP) will be replaced.** In the coming weeks, an MCP server over HTTP that is built into Lighthouse takes their place, so you will have nothing extra to install. Until then, they keep working as described here. We will share more details later. The REST API they use [will be retired](./concepts/api-versioning.html#rest-will-be-retired) as well, so keep this in mind before you build something new on top of them.

- TOC
{:toc}

## Choose the Right Option

Lighthouse currently offers three main automation entry points:

| Option | Best for | Package |
| --- | --- | --- |
| CLI | Shell scripts, CI jobs, coding agents with terminal access, quick ad-hoc inspection | [@letpeoplework/lighthouse-cli](https://www.npmjs.com/package/@letpeoplework/lighthouse-cli) |
| MCP stdio | Local AI clients such as VS Code / GitHub Copilot, Claude Code, or other tools that can start a local process | [@letpeoplework/lighthouse-mcp-stdio](https://www.npmjs.com/package/@letpeoplework/lighthouse-mcp-stdio) |
| MCP HTTP | Shared or hosted AI setups such as Microsoft Copilot Studio, container deployments, remote development environments, and web-based clients that need a network endpoint | [@letpeoplework/lighthouse-mcp-http](https://www.npmjs.com/package/@letpeoplework/lighthouse-mcp-http) |

If your AI client can run terminal commands, the CLI is often the fastest way to automate Lighthouse. If your AI client supports MCP, use either the local stdio server or the shared HTTP server depending on your deployment model.

## Packages and Downloads

The current Lighthouse automation packages are published on npm:

- [@letpeoplework/lighthouse-cli](https://www.npmjs.com/package/@letpeoplework/lighthouse-cli)
- [@letpeoplework/lighthouse-mcp-stdio](https://www.npmjs.com/package/@letpeoplework/lighthouse-mcp-stdio)
- [@letpeoplework/lighthouse-mcp-http](https://www.npmjs.com/package/@letpeoplework/lighthouse-mcp-http)

Lighthouse also ships ready-to-download assets from the latest `lighthouse-clients` release:

- [lighthouse-mcp-stdio.mcpb](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-mcp-stdio.mcpb) for one-click MCP bundle installation in clients that support the [MCPB format](https://github.com/modelcontextprotocol/mcpb)
- [lighthouse-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-skill.zip) for installing the Lighthouse agent skill directly as a reusable Lighthouse-specific guidance pack
- [lighthouse-refinement-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-refinement-skill.zip) and [lighthouse-daily-flow-review-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-daily-flow-review-skill.zip), two skills for recurring Team routines, see [Skills for Team Routines](#skills-for-team-routines)
- [lighthouse-reports-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-reports-skill.zip), a skill that shows a saved report the way Lighthouse shows it, see [Skill for Reports](#skill-for-reports)

Think of these as two different deliverables:

- `lighthouse-mcp-stdio.mcpb` is a packaged MCP server setup for clients that support MCPB
- `lighthouse-skill.zip` is a packaged Lighthouse skill for clients that support importing custom skills, prompt bundles, or agent capabilities

## Authentication and API Keys

If your Lighthouse instance runs without authentication, the examples on this page usually work with just the target URL.

If authentication is enabled, non-browser clients should use an API key. Create and manage those keys from [Settings → Access → API Keys](./settings/apikeys.html). The full authentication setup is described in [Authentication](./Installation/authentication.html).

{: .note}
API keys are intended for CLI usage, MCP servers, scripts, and other non-browser automation paths. Browser sign-in still uses the normal Lighthouse authentication flow.

Most client packages expect the key in the `LIGHTHOUSE_API_KEY` environment variable, or let you provide it during the CLI connection flow.

## CLI for Scripting and Automation

Use the CLI when you want a terminal-first workflow, a scriptable JSON interface, or a straightforward way for coding agents to access Lighthouse data.

### Install

```bash
npm install -g @letpeoplework/lighthouse-cli
```

You can also install it globally with pnpm:

```bash
pnpm add -g @letpeoplework/lighthouse-cli
```

If you prefer release installers instead of npm tooling, use the latest published installer assets.

Linux and macOS:

```bash
curl -fsSL https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/install.sh | bash
```

Windows:

```powershell
irm https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/install.ps1 | iex
```

{: .note}
The installer route is useful when you want the CLI available directly as `lh` without relying on `npx` or a local package install inside a project.

### Connect to a Server

```bash
lh connection connect --mode server --url https://lighthouse.example.com
```

If the target Lighthouse instance requires authentication, either pass the key during connect or inject it through the environment.

```bash
lh connection connect --mode server --url https://lighthouse.example.com --api-key <key>
```

```bash
LIGHTHOUSE_API_KEY=<key> lh connection connect --mode server --url https://lighthouse.example.com
```

For the local standalone desktop app, you can skip the URL and let the CLI discover Lighthouse automatically.

```bash
lh connection connect --mode standalone
```

### Script Example

The CLI supports machine-readable output through `--json`, which makes it a good fit for shell pipelines and CI.

```bash
LIGHTHOUSE_API_KEY=<key> \
lh metrics team --id 1 --metrics throughput,cycleTime --json
```

The work in progress (`lh metrics team --metrics wip` or `lh metrics portfolio --metrics wip`) carries Lighthouse's staleness answer for every Work Item: `isStale`, and in `staleReasons` why, such as `{ "kind": "TimeInState", "days": 12, "stateName": "Review" }` or `{ "kind": "BlockedDuration", "days": 6 }`. It is the same answer the [Stale Items Overview](./metrics/flow-overview.html#what-counts-as-stale) shows, so a script never has to apply the thresholds itself. The MCP tool `lighthouse_team_metrics_wip` returns the same fields, and its summary names the stale Work Items.

Another common automation pattern is to list teams, pick an ID, and run a forecast.

```bash
LIGHTHOUSE_API_KEY=<key> lh team list --json
LIGHTHOUSE_API_KEY=<key> lh forecast manual --team-id 1 --remaining 12 --json
```

### Read a Report

The [reports](./reports/reports.html) of a Team or Portfolio can be read too. List them to find a report's ID, then read it:

```bash
LIGHTHOUSE_API_KEY=<key> lh report list --team-id 1 --json
LIGHTHOUSE_API_KEY=<key> lh report get --team-id 1 --id 3 --json
```

Use `--portfolio-id` instead of `--team-id` for a Portfolio's reports. The same reads are available over MCP as `lighthouse_team_report_list`, `lighthouse_team_report_get`, `lighthouse_portfolio_report_list` and `lighthouse_portfolio_report_get`.

- **Read-only.** The CLI and the MCP tools never create, change or delete a report.
- **Raw values.** With `--json` (or over MCP), you get the report as Lighthouse sends it: both windows and every value, unrounded, with no change or percentage worked out. For a Then & Now report, Then is the value frozen when the report was created, never rebuilt from today's metrics. Without `--json`, `lh` prints a short summary: the report's name, its Team or Portfolio and its windows.
- **Your own permissions.** A reader without access to the Team or Portfolio is told so. A Lighthouse older than Reports is named as the reason, with a hint to upgrade.

To list every report you can read, across all your Teams and Portfolios, leave out the owner:

```bash
LIGHTHOUSE_API_KEY=<key> lh report list --json
```

Each report carries its owner's kind and name (`ownerKind`, `ownerName`) next to its id, name, type and creation date. The MCP tool `lighthouse_report_list` does the same and takes no arguments. Reports of Teams and Portfolios you cannot read are left out, as on the [Reports page](./reports/reports.html#the-reports-page). To read one of them, look up its Team's or Portfolio's id with `lh team list` or `lh portfolio list`, then use `report get` or the `get` tools above.

{: .note}
Listing every report needs `lighthouse-cli` and the MCP servers from the next release of the Lighthouse clients, which has not shipped yet. Until then, list a Team's or a Portfolio's reports with `--team-id` or `--portfolio-id`.

To lay a report out as a dashboard or a document, with the change and the percentage exactly as the Reports tab shows them, use the [Skill for Reports](#skill-for-reports).

## MCP for AI Clients

MCP lets AI tools call Lighthouse functionality as tools instead of relying on pasted screenshots or manually copied metrics. Lighthouse supports both a local stdio MCP server and a shared HTTP MCP server.

### MCP stdio for Local Clients

Use `@letpeoplework/lighthouse-mcp-stdio` when your AI client can launch a local process on the same machine.

You can start it directly with `npx`:

```bash
npx -y @letpeoplework/lighthouse-mcp-stdio
```

### VS Code / GitHub Copilot Example

Add the server to `.vscode/mcp.json` or your user MCP configuration:

```json
{
  "servers": {
    "lighthouse": {
      "type": "stdio",
      "command": "npx",
      "args": ["-y", "@letpeoplework/lighthouse-mcp-stdio"],
      "env": {
        "LIGHTHOUSE_URL": "https://lighthouse.example.com",
        "LIGHTHOUSE_API_KEY": "replace-me"
      }
    }
  }
}
```

If you are using the local Lighthouse standalone app, you can usually omit `LIGHTHOUSE_URL` and let the package discover the running instance.

### MCPB Bundle

If your client supports `.mcpb` bundles, the quickest setup is the latest [lighthouse-mcp-stdio.mcpb](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-mcp-stdio.mcpb). Download the file, open it in your MCP-capable client, and provide the Lighthouse URL and optional API key when prompted.

### MCP HTTP for Shared Setups

Use `@letpeoplework/lighthouse-mcp-http` when you want one hosted MCP endpoint that multiple users or clients can share.

Run it locally with `npx`:

```bash
LIGHTHOUSE_URL=https://lighthouse.example.com \
LIGHTHOUSE_API_KEY=replace-me \
HOST=127.0.0.1 \
PORT=3333 \
npx -y @letpeoplework/lighthouse-mcp-http
```

This exposes:

- `GET /health` for health checks
- `POST /mcp` for MCP requests

Client configuration then points to the MCP endpoint:

```json
{
  "servers": {
    "lighthouse": {
      "type": "http",
      "url": "http://127.0.0.1:3333/mcp"
    }
  }
}
```

## Run MCP HTTP in Docker

For containerized or remote setups, use the published Docker image:

```bash
docker run --rm \
  -p 3000:3000 \
  -e HOST=0.0.0.0 \
  -e PORT=3000 \
  -e LIGHTHOUSE_URL=https://lighthouse.example.com \
  -e LIGHTHOUSE_API_KEY=replace-me \
  ghcr.io/letpeoplework/lighthouse-clients/mcp-http:latest
```

Point your client to `http://<host>:3000/mcp` once the container is running.

{: .recommendation}
Use MCP stdio for personal local setups and MCP HTTP for shared or hosted setups. If your workflow is mostly shell-based, prefer the CLI.

## Microsoft Copilot Studio

Copilot Studio calls MCP servers over the network, so it needs the MCP HTTP server. The local stdio server is not an option here, because Copilot Studio cannot start a process on your machine.

Before you start, make sure you have:

- A reachable `@letpeoplework/lighthouse-mcp-http` deployment served over HTTPS with a certificate Copilot Studio trusts.
- A Lighthouse API key created under [Settings → Access → API Keys](./settings/apikeys.html).

### Add Lighthouse as an MCP Tool

1. Open your agent in Copilot Studio and go to **Tools**.
2. Select **Add a tool**, then **New tool**, then **Model Context Protocol**.
3. Fill in **Server name** and **Server description**. The agent orchestrator uses the description to decide when to call Lighthouse, so describe the capability rather than the product, for example "Flow metrics, forecasts, teams and portfolios from Lighthouse".
4. Set **Server URL** to your MCP endpoint, including the `/mcp` path:

    ```text
    https://lighthouse.example.com/mcp
    ```

5. Select **API key** as the authentication type.
6. Set **Type** to **Header**.
7. Enter `X-Api-Key` as the header name.
8. Select **Create**, then **Create a new connection**, paste your Lighthouse API key, and select **Add to agent**.

{: .important}
The header name must be exactly `X-Api-Key`. The MCP HTTP server reads the caller's key from that header and forwards it to Lighthouse, so each agent user drives Lighthouse under their own key and their own permissions. `Authorization` is reserved for OAuth bearer tokens and does not work with an API key.

If you build a custom connector in Power Apps instead of using the wizard, the same rule applies on the **Security** tab: **Parameter label** is only the text shown when someone creates a connection, while **Parameter name** is the actual HTTP header and must be `X-Api-Key`, with **Parameter location** set to **Header**.

### URL and Transport Notes

- The `/mcp` suffix is required. The MCP HTTP server only serves MCP requests on that path, and a URL without it returns `404`.
- Do not add `/mcp` twice. In a custom connector, the host, base URL and operation path are combined, so a base URL of `/mcp` together with an operation path of `/mcp` produces `/mcp/mcp` and fails.
- Copilot Studio supports the Streamable HTTP transport only. The Lighthouse MCP HTTP server speaks Streamable HTTP, so no extra configuration is needed.
- Tool responses are TOON-encoded rather than JSON. Copilot Studio handles this fine, but raw tool output looks different from plain JSON.

### Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| `404` when the connector is tested | The server URL is missing `/mcp`, or `/mcp` was set in both the base URL and the operation path | Use exactly one `/mcp` in the final URL |
| `401` with a `WWW-Authenticate` header | No credential reached the server | Check that the header name is `X-Api-Key` and that the connection actually holds a key |
| A call reports `429` or too many requests | The connection uses an API key in the older form, without `lh_` at the start, and Lighthouse has reached its [limit on slow key checks](./settings/apikeys.html#too-many-attempts). Either the key has not signed in since the update, or it is mistyped or was deleted | Wait the number of seconds in the `Retry-After` header and try again, or create a new key and put it into the connection, which helps at once |
| `406 Not Acceptable` | The request did not accept both `application/json` and `text/event-stream` | Expected when probing by hand with `curl`; Copilot Studio sends the correct `Accept` header itself |
| Tools appear, but every call reports `unauthorized` | The API key is wrong, revoked, or lacks permission for the requested data | Re-create the key under Settings → Access → API Keys and update the connection |

## Lighthouse Agent Skill

The Lighthouse skill is its own deliverable, separate from the CLI. It comes as a zip and, for assistants that support it, with the MCP server itself (see [Skills From the MCP Server](#skills-from-the-mcp-server)). It gives an LLM a ready-made kickstart for using Lighthouse effectively: when to use MCP tools, when to fall back to the CLI, how to connect to Lighthouse, and how to interpret Lighthouse flow metrics and forecasts.

You can install or inspect it here:

- [Agent Skills directory](https://agentskills.io/home)
- [Latest Lighthouse skill download](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-skill.zip)

### Skills From the MCP Server

Use Claude Code or VS Code with GitHub Copilot, or another assistant that supports the MCP Skills extension? Connect the Lighthouse MCP server and all skills come with it, always matching your server version. For other assistants, download the zips.

- **All skills, nothing to install.** The Lighthouse skill, the [Skills for Team Routines](#skills-for-team-routines) and the [Skill for Reports](#skill-for-reports) are built into the MCP server. Every MCP server package serves them: stdio, the MCPB bundle and MCP HTTP, as npm package or container.
- **Always your version.** The server serves the skills of its own release, so after an update the skills match the tools.
- **Remove an installed zip.** If you imported a skill zip into such an assistant before, remove it, or the assistant has the same skill twice.
- **Approve again after an update.** Your assistant may ask you to approve the Lighthouse skills again after a server update, because their files changed.
- **Turn it off.** Set `LIGHTHOUSE_SKILLS_ENABLED=false` on the MCP server, or switch off **Serve the Lighthouse skills** in the settings of the MCPB bundle. The server then offers no skills, and every tool keeps working. Unset or empty also means on. Empty, `true` or `false` in any case (spaces ignored) need no warning; any other value keeps the skills on and the server warns at start.

Assistants that do not support the MCP Skills extension see no difference: use the zips as before.

### What the Skill Does

The skill does not replace the CLI or MCP. Instead, it teaches the LLM how to use those deliverables well.

Typical benefits include:

- Choosing the right access path: MCP tools first, CLI as fallback
- Guiding the model toward Lighthouse-specific commands and prompts
- Explaining how to authenticate with API keys when needed
- Improving the quality of flow-metrics and forecasting interpretation

### How to Use It

1. Import the [lighthouse-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-skill.zip) into a client that supports custom skills or prompt bundles.
2. Give the client access to Lighthouse through either the CLI or an MCP server.
3. Ask the model to use Lighthouse for a concrete task such as team metrics, forecasting, or portfolio analysis.

### Recommended Combinations

The skill works best together with one of the actual access mechanisms:

- **Skill + MCP stdio**: best for local VS Code / GitHub Copilot or Claude-style setups where the model can call Lighthouse tools directly
- **Skill + MCP HTTP**: best for shared or hosted AI environments where multiple clients connect to one MCP endpoint
- **Skill + CLI**: best for terminal-capable coding agents, shell workflows, and environments where MCP is not available

In short, the skill improves the model's Lighthouse behavior, while the CLI and MCP packages provide the real connectivity.

### Example Usage Pattern

One practical setup is:

1. Install the Lighthouse skill in the AI client.
2. Connect Lighthouse through MCP or the CLI.
3. Start with a task like: "Use Lighthouse to analyze the last 30 days of throughput and cycle time for team 1, then explain the delivery risks."

This is especially useful if your client supports importing custom skills or prompt bundles and you want the model to begin with Lighthouse-specific guidance instead of a blank prompt.

### Skills for Team Routines

Two more skills build on the Lighthouse skill above, each walking an assistant through one recurring Team routine. Import them the same way as the Lighthouse skill:

- **Refinement** gets a Team ready for its next [Refinement](./teams/detail.html#refinement): whether to refine more or stop, and which Work Items are worth the session's time. A developer can ask which Work Items wait for their vote, and vote or comment once they confirm. Try: "Are we ready for Thursday's Refinement?"
- **Daily Flow Review** opens a Team's daily with what to decide and discuss today: Work Items that are blocked, stale, past the SLE or at risk of missing it, and WIP over its limit, each as a question for the Team, never a task for a person. A stale Work Item comes with the reason Lighthouse gave, such as "12 days in Review", and one already listed as blocked is not listed twice. Which Work Items are stale is always [Lighthouse's own answer](./metrics/flow-overview.html#what-counts-as-stale): against an older Lighthouse that does not say, the skill tells you so instead of working it out itself. Try: "What should Gravity discuss today?"

Downloads:

- [lighthouse-refinement-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-refinement-skill.zip)
- [lighthouse-daily-flow-review-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-daily-flow-review-skill.zip)

### Skill for Reports

The **Reports** skill shows a report saved in Lighthouse to someone outside Lighthouse: as a one-page dashboard, a slide, a table or a document. It reads the report through the [report tools](#read-a-report) and lays it out the way the Reports tab does, so every number, date and word is the one Lighthouse shows:

- A header with the Team or Portfolio, the report, both windows and the day it was read.
- The summary, then one block per metric with Then, Now, the change and the percentage, rounded as in Lighthouse.
- A "—" stays a "—", with its reason. Then is never rebuilt from today's metrics.
- The terms your Lighthouse uses, such as your own word for Work Items.
- "Data from Lighthouse by LetPeopleWork" at the end.

If you ask for the assistant's own take, it goes under its own heading, apart from the report's numbers. Without a connection to Lighthouse, the skill works from an [exported PDF](./reports/reports.html#export-pdf) or values you paste, and says so in the header. Today the skill knows the Then & Now report. Import it the same way as the Lighthouse skill, which it builds on. Try: "Make a one-page dashboard of Team Lightspeed's Then & Now report for our sponsor."

Download: [lighthouse-reports-skill.zip](https://github.com/LetPeopleWork/lighthouse-clients/releases/latest/download/lighthouse-reports-skill.zip)

## Example Prompts and Workflows

Once connected through CLI or MCP, common workflows look like this:

- "List all Lighthouse teams and show me their IDs."
- "Run a forecast for team 1 with 12 remaining items."
- "Get throughput and cycle time for the last 30 days and summarize the risks."
- "Show portfolio metrics as raw JSON so I can use them in a script."

For a shell-first workflow, the CLI is often enough. For natural-language, tool-driven conversations inside an AI client, prefer MCP.

## Usage Data

The clients ask before they send any usage data to your Lighthouse, and nothing is sent without a yes. Today `lh` asks, once per Lighthouse and only in a terminal; `lh config usage-data` shows your answer, `lh config usage-data on` and `off` change it, and `DO_NOT_TRACK` always wins. Usage data never changes what a client prints or its exit code. What is sent, what is kept on your machine and how to change your mind are on the [Usage Data](./settings/usagedata.html) page.

## Related Documentation

- [Settings → Access → API Keys](./settings/apikeys.html)
- [Authentication](./Installation/authentication.html)
- [Organization settings](./settings/organization.html)
- [Settings](./settings/settings.html)