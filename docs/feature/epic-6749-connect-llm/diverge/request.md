# DIVERGE request: Epic 6749, Connect your LLM to Lighthouse in one minute

Feature id: `epic-6749-connect-llm`. Validated job: `job-assistant-user-reach-lighthouse-from-the-assistant-i-already-use`
in `docs/product/jobs.yaml` (DISCOVER 2026-12-08, VALIDATED at low confidence).

## The requester's words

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

## Host-supplied context (not requester words)

source: host-summary

> - DISCOVER evidence O1-O10 is in the job's `note` in `docs/product/jobs.yaml`.
> - Story #6709 (skills over MCP, Skills extension, SDK v2) is finished in `/storage/repos/lighthouse-clients` but not
>   yet released; its DIVERGE ranked "the Lighthouse backend holds the skills" last (2.63) at that time, when MCP was
>   still a separate product. See `/storage/repos/lighthouse-clients/docs/feature/story-6709-skills-over-mcp/diverge/`.
> - Today's MCP: `lighthouse-mcp-stdio` (npx, MCPB bundle) and `lighthouse-mcp-http` (container) in the Clients repo,
>   both over the public HTTP API with `X-Api-Key`; mcp-http also has an OAuth pass-through mode.
> - Backend: C# .NET ASP.NET Core, hexagonal; auth = cookie (browser), X-Api-Key (CLI/scripts), IdP bearer (today only
>   the mcp-http OAuth mode); RBAC via `IRbacAdministrationService`. Standalone desktop build runs the same server
>   locally.
